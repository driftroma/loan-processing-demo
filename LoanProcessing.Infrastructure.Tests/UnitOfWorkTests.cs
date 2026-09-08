using LoanProcessing.Common;
using LoanProcessing.Domain.Contracts;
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

        // 1. Сохраняем заявку
        await using (var seedContext = _fixture.CreateDbContext())
        {
            seedContext.LoanApplications.Add(application);
            await seedContext.SaveChangesAsync();
        }

        // 2. Создаём ПЕРВЫЙ контракт через SQL (минуя доменную валидацию)
        // Это обходит MarkContractCreated, который вызывается в билдере
        var firstContractId = Guid.NewGuid();
        await using (var sqlContext = _fixture.CreateDbContext())
        {
            var sql = """
                INSERT INTO loans.loan_contracts 
                ("Id", "LoanApplicationId", "BorrowerId", "Amount", "TermMonths", "StartDate", "Status", "Version")
                VALUES 
                (@p0, @p1, @p2, @p3, @p4, @p5, @p6, @p7)
                """;

            await sqlContext.Database.ExecuteSqlRawAsync(
                sql,
                firstContractId,
                application.Id,
                application.BorrowerId,
                application.RequestedAmount,
                application.TermMonths,
                TestDates.ContractStartDate,
                "Active",
                0L
            );
        }

        // 3. Пытаемся добавить ВТОРОЙ контракт через EF Core с тем же LoanApplicationId
        await using var actContext = _fixture.CreateDbContext();
        var secondContract = new LoanContract(
            id: Guid.NewGuid(),
            scheduleItems: new List<PaymentScheduleItem>(),
            loanApplicationId: application.Id,  // Дубликат!
            borrowerId: application.BorrowerId,
            termMonths: application.TermMonths,
            amount: application.RequestedAmount,
            startDate: TestDates.ContractStartDate.AddDays(1)
        );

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