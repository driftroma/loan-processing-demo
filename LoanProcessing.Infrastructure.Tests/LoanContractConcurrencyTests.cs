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

public class LoanContractConcurrencyTests : IClassFixture<InfrastructureTestFixture>
{
    private readonly InfrastructureTestFixture _fixture;
    private static readonly ILogger<UnitOfWork> UnitOfWorkLogger =
        NullLogger<UnitOfWork>.Instance;

    public LoanContractConcurrencyTests(InfrastructureTestFixture fixture)
    {
        _fixture = fixture;
    }
     [Fact]
    public async Task TwoConcurrentPayments_ShouldAllowOnlyOneSave_WhenSameContractWasLoadedTwice()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();
        const string idempotencyToken = "abc";
        const string idempotencyTokenTwo = "dfg";
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();   
        var contract = LoanContractBuilder
            .Active(application)
            .Build();

        await using (var seed = _fixture.CreateDbContext())
        {
            seed.LoanApplications.Add(application);
            seed.LoanContracts.Add(contract);
            await seed.SaveChangesAsync();
        }

        await using var context1 = _fixture.CreateDbContext();
        await using var context2 = _fixture.CreateDbContext();

        var contract1 = await context1.LoanContracts
            .Include(x => x.ScheduleItems)
            .Include(x => x.Payments)
            .SingleAsync(x => x.Id == contract.Id);

        var contract2 = await context2.LoanContracts
            .Include(x => x.ScheduleItems)
            .Include(x => x.Payments)
            .SingleAsync(x => x.Id == contract.Id);
        
        var paymentAmount1 = contract1.RemainingAmount;
        var paymentAmount2 = contract2.RemainingAmount;

        Assert.True(paymentAmount1 > 0);
        Assert.True(paymentAmount2 > 0);

        // Act
        var result1 = contract1.RegisterPayment(
            TestDates.PaymentEffectiveDate,
            paymentAmount1,
            TestTime.PaymentRecordedAt,
            idempotencyToken);

        var result2 = contract2.RegisterPayment(
            TestDates.PaymentEffectiveDate,
            paymentAmount2,
            TestTime.PaymentRecordedAt,
            idempotencyTokenTwo);

        // Assert domain-level result
        Assert.True(result1.IsSuccess, result1.Error?.Message ?? result1.Error?.Code);
        Assert.True(result2.IsSuccess, result2.Error?.Message ?? result2.Error?.Code);

        await context1.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => context2.SaveChangesAsync());

        await using var assertContext = _fixture.CreateDbContext();

        var savedContract = await assertContext.LoanContracts
            .Include(x => x.ScheduleItems)
            .Include(x => x.Payments)
            .SingleAsync(x => x.Id == contract.Id);

        Assert.Single(savedContract.Payments);
        Assert.Equal(0m, savedContract.RemainingAmount);
    }
    
    [Fact]
    public async Task SaveChanges_WhenTwoPaymentsUseSameContractVersion_AllowsOnlyOneSave()
    {
        // Arrange
        const string idempotencyToken = "abc";
        const string idempotencyTokenTwo = "dfg";
        await _fixture.ResetDatabaseAsync();

        const decimal loanAmount = 12_000m;
        const decimal paymentAmount = 1_000m;

        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(loanAmount)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .Build();

        await using (var seedContext = _fixture.CreateDbContext())
        {
            // ВАЖНО: сохраняем application из-за FK
            seedContext.LoanApplications.Add(application);
            seedContext.LoanContracts.Add(contract);

            await seedContext.SaveChangesAsync();
        }

        await using var context1 = _fixture.CreateDbContext();
        await using var context2 = _fixture.CreateDbContext();

        var repository1 = new LoanContractRepository(context1);
        var repository2 = new LoanContractRepository(context2);

        var unitOfWork1 = new UnitOfWork(context1, UnitOfWorkLogger);
        var unitOfWork2 = new UnitOfWork(context2, UnitOfWorkLogger);

        // КРИТИЧЕСКИ ВАЖНО:
        // оба агрегата читаются ДО первого SaveChanges.
        var contract1 = await repository1.GetByIdAsync(contract.Id);
        var contract2 = await repository2.GetByIdAsync(contract.Id);

        Assert.NotNull(contract1);
        Assert.NotNull(contract2);

        Assert.Equal(contract1!.Version, contract2!.Version);

        var originalVersion = contract1.Version;

        // Act — обе операции валидны на одной версии договора.
        var paymentResult1 = contract1.RegisterPayment(
            TestDates.PaymentEffectiveDate,
            paymentAmount,
            TestTime.PaymentRecordedAt,
            idempotencyToken);

        var paymentResult2 = contract2.RegisterPayment(
            TestDates.PaymentEffectiveDate,
            paymentAmount,
            TestTime.PaymentRecordedAt,
            idempotencyTokenTwo);

        // Сначала доказываем, что domain не отверг второй платёж.
        Assert.True(
            paymentResult1.IsSuccess,
            paymentResult1.Error?.Message);

        Assert.True(
            paymentResult2.IsSuccess,
            paymentResult2.Error?.Message);

        Assert.Equal(originalVersion + 1, contract1.Version);
        Assert.Equal(originalVersion + 1, contract2.Version);

        // Первый запрос сохраняется.
        var firstSaveResult =
            await unitOfWork1.SaveChangesAsync();

        // Второй использует stale Version.
        var secondSaveResult =
            await unitOfWork2.SaveChangesAsync();

        // Assert
        Assert.True(
            firstSaveResult.IsSuccess,
            firstSaveResult.Error?.Message);

        Assert.True(secondSaveResult.IsFailed);

        Assert.Equal(
            LoanErrors.LoanContractConcurrencyConflict.Code,
            secondSaveResult.Error!.Code);

        // Проверяем фактическое состояние PostgreSQL.
        await using var assertContext =
            _fixture.CreateDbContext();

        var savedContract = await assertContext.LoanContracts
            .AsNoTracking()
            .Include(x => x.ScheduleItems)
            .Include(x => x.Payments)
            .SingleAsync(x => x.Id == contract.Id);

        Assert.Single(savedContract.Payments);

        Assert.Equal(
            paymentAmount,
            savedContract.TotalPaymentsAmount);

        Assert.Equal(
            loanAmount - paymentAmount,
            savedContract.RemainingAmount);

        Assert.Equal(
            originalVersion + 1,
            savedContract.Version);
    }
    
    [Fact]
    public async Task SaveChanges_WhenTwoPaymentsUseSameContractVersion_SaveChangesReturnError()
    {
        // Arrange
        const string idempotencyToken = "abc";
        const string idempotencyTokenTwo = "dfg";
        await _fixture.ResetDatabaseAsync();

        const decimal loanAmount = 12_000m;
        const decimal paymentAmount = 1_000m;

        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(loanAmount)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .Build();

        await using (var seedContext = _fixture.CreateDbContext())
        {
            // ВАЖНО: сохраняем application из-за FK
            seedContext.LoanApplications.Add(application);
            seedContext.LoanContracts.Add(contract);

            await seedContext.SaveChangesAsync();
        }

        await using var context1 = _fixture.CreateDbContext();
        await using var context2 = _fixture.CreateDbContext();

        var repository1 = new LoanContractRepository(context1);
        var repository2 = new LoanContractRepository(context2);

        var unitOfWork1 = new UnitOfWork(context1, UnitOfWorkLogger);
        var unitOfWork2 = new UnitOfWork(context2, UnitOfWorkLogger);

        // КРИТИЧЕСКИ ВАЖНО:
        // оба агрегата читаются ДО первого SaveChanges.
        var contract1 = await repository1.GetByIdAsync(contract.Id);
        var contract2 = await repository2.GetByIdAsync(contract.Id);

        Assert.NotNull(contract1);
        Assert.NotNull(contract2);

        Assert.Equal(contract1!.Version, contract2!.Version);

        var originalVersion = contract1.Version;

        // Act — обе операции валидны на одной версии договора.
        var paymentResult1 = contract1.RegisterPayment(
            TestDates.PaymentEffectiveDate,
            paymentAmount,
            TestTime.PaymentRecordedAt,
            idempotencyToken);

        var paymentResult2 = contract2.RegisterPayment(
            TestDates.PaymentEffectiveDate,
            paymentAmount,
            TestTime.PaymentRecordedAt,
            idempotencyTokenTwo);

        // Сначала доказываем, что domain не отверг второй платёж.
        Assert.True(
            paymentResult1.IsSuccess,
            paymentResult1.Error?.Message);

        Assert.True(
            paymentResult2.IsSuccess,
            paymentResult2.Error?.Message);

        Assert.Equal(originalVersion + 1, contract1.Version);
        Assert.Equal(originalVersion + 1, contract2.Version);

        // Первый запрос сохраняется.
        var firstSaveResult =
            await unitOfWork1.SaveChangesAsync();

        // Второй использует stale Version.
        var secondSaveResult =
            await unitOfWork2.SaveChangesAsync();

        // Assert
        Assert.True(firstSaveResult.IsSuccess);

        Assert.True(secondSaveResult.IsFailed);
        Assert.Equal(
            LoanErrors.LoanContractConcurrencyConflict.Code,
            secondSaveResult.Error!.Code);
    }


}

