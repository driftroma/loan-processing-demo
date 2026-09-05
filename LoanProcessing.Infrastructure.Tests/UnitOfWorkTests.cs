using LoanProcessing.Common;
using LoanProcessing.Infrastructure.Persistence;
using LoanProcessing.Infrastructure.Repositories;
using LoanProcessing.Infrastructure.Tests.Fixtures;
using LoanProcessing.Testing.Builders;
using LoanProcessing.Testing.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace LoanProcessing.Infrastructure.Tests;

[Collection(InfrastructureTestCollection.Name)]
public class UnitOfWorkTests
{
    private readonly InfrastructureTestFixture _fixture;
    private static readonly ILogger<UnitOfWork> UnitOfWorkLogger =
        NullLogger<UnitOfWork>.Instance;
    public UnitOfWorkTests(InfrastructureTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task SaveChangesAsync_ShouldReturnConflict_WhenLoanApplicationAlreadyHasContract()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();

        var application = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();
    
        var firstContract = LoanContractBuilder
            .Active(application)
            .Build();

        var secondContract = LoanContractBuilder
            .Active(application)
            .WithStartDate(TestDates.ContractStartDate.AddDays(1))
            .Build();

        // 1. Сохраняем заявку и первый контракт в одном контексте
        await using (var seedContext = _fixture.CreateDbContext())
        {
            seedContext.LoanApplications.Add(application);
            seedContext.LoanContracts.Add(firstContract);
            await seedContext.SaveChangesAsync();
        } // Контекст уничтожается, Change Tracker чист

        // 2. Во втором (чистом) контексте добавляем только второй контракт
        await using var actContext = _fixture.CreateDbContext();
        actContext.LoanContracts.Add(secondContract);
    
        var unitOfWork = new UnitOfWork(actContext, UnitOfWorkLogger);

        // Act
        var result = await unitOfWork.SaveChangesAsync();

        // Assert
        Assert.True(result.IsFailed);

        Assert.Equal(
            LoanErrors.LoanContractAlreadyExists.Code,
            result.Error!.Code);

        Assert.Equal(
            LoanErrors.LoanContractAlreadyExists.Type,
            result.Error.Type);
    }
    
   [Fact]
    public async Task SaveChangesAsync_WhenPaymentIdempotencyKeyIsDuplicated_ReturnsPaymentIdempotencyConflict()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();

        const string idempotencyKey =
            "payment-request-123";

        const decimal loanAmount = 12_000m;
        const decimal paymentAmount = 1_000m;

        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(loanAmount)
            .Build();

        /*
         * Создаём один договор,
         * уже содержащий первый платёж.
         */
        var contract = LoanContractBuilder
            .Active(application)
            .WithPayment(
                TestDates.PaymentEffectiveDate,
                paymentAmount,
                TestTime.PaymentRecordedAt,
                idempotencyKey)
            .Build();

        var firstPayment =
            Assert.Single(contract.Payments);

        /*
         * Сохраняем application, contract
         * и первый payment в PostgreSQL.
         */
        await using (var seedContext =
                     _fixture.CreateDbContext())
        {
            seedContext.LoanApplications.Add(application);
            seedContext.LoanContracts.Add(contract);

            await seedContext.SaveChangesAsync();
        }

        Guid duplicatePaymentId;
        long persistedVersion;
        decimal persistedRemainingAmount;

        /*
         * Создаём новый DbContext и загружаем
         * тот же договор из PostgreSQL.
         */
        await using (var actContext =
                     _fixture.CreateDbContext())
        {
            var repository =
                new LoanContractRepository(actContext);

            var persistedContract =
                await repository.GetByIdAsync(contract.Id);

            Assert.NotNull(persistedContract);

            persistedVersion =
                persistedContract.Version;

            persistedRemainingAmount =
                persistedContract.RemainingAmount;

            Assert.Single(persistedContract.Payments);

            /*
             * Добавляем второй платёж к тому же договору
             * и с тем же idempotency key.
             *
             * Domain сейчас это разрешает.
             * Конфликт должен обнаружить PostgreSQL.
             */
            var duplicatePaymentResult =
                persistedContract.RegisterPayment(
                    TestDates.PaymentEffectiveDate,
                    paymentAmount,
                    TestTime.PaymentRecordedAt,
                    idempotencyKey);

            Assert.True(
                duplicatePaymentResult.IsSuccess,
                duplicatePaymentResult.Error?.Message);

            duplicatePaymentId =
                duplicatePaymentResult.Value;

            /*
             * В текущем ChangeTracker находятся два платежа:
             * сохранённый и новый несохранённый.
             */
            Assert.Equal(
                2,
                persistedContract.Payments.Count);

            Assert.NotEqual(
                firstPayment.Id,
                duplicatePaymentId);

            var unitOfWork =
                new UnitOfWork(actContext, UnitOfWorkLogger);

            // Act
            var result =
                await unitOfWork.SaveChangesAsync();

            // Assert результата UnitOfWork
            Assert.True(
                result.IsFailed,
                "SaveChanges должен завершиться конфликтом.");

            Assert.NotNull(result.Error);

            Assert.Equal(
                PaymentErrors.IdempotencyKeyAlreadyExists.Code,
                result.Error.Code);

            Assert.Equal(
                PaymentErrors.IdempotencyKeyAlreadyExists.Type,
                result.Error.Type);
        }

        /*
         * Проверяем PostgreSQL новым контекстом.
         *
         * Нельзя использовать actContext:
         * после failed SaveChanges в нём остаются
         * отслеживаемые несохранённые изменения.
         */
        await using var assertContext =
            _fixture.CreateDbContext();

        var savedContract =
            await assertContext.LoanContracts
                .AsNoTracking()
                .Include(x => x.Payments)
                .Include(x => x.ScheduleItems)
                .SingleAsync(x => x.Id == contract.Id);

        var savedPayment =
            Assert.Single(savedContract.Payments);

        /*
         * В БД остался только первоначальный платёж.
         */
        Assert.Equal(
            firstPayment.Id,
            savedPayment.Id);

        /*
         * ID второго платежа в БД отсутствует.
         */
        Assert.DoesNotContain(
            savedContract.Payments,
            payment => payment.Id == duplicatePaymentId);

        /*
         * Изменение версии договора,
         * выполненное вторым RegisterPayment,
         * тоже должно было откатиться.
         */
        Assert.Equal(
            persistedVersion,
            savedContract.Version);

        /*
         * Сумма платежей и остаток не должны
         * учитывать второй платёж.
         */
        Assert.Equal(
            paymentAmount,
            savedContract.TotalPaymentsAmount);

        Assert.Equal(
            persistedRemainingAmount,
            savedContract.RemainingAmount);
    }
}