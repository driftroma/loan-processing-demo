using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;
using LoanProcessing.Infrastructure.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace LoanProcessing.Infrastructure.Tests;

public class LoanContractConcurrencyTests : IClassFixture<InfrastructureTestFixture>
{
    private readonly InfrastructureTestFixture _fixture;

    public LoanContractConcurrencyTests(InfrastructureTestFixture fixture)
    {
        _fixture = fixture;
    }
     [Fact]
    public async Task TwoConcurrentPayments_ShouldAllowOnlyOneSave_WhenSameContractWasLoadedTwice()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();

        var contract = CreateValidLoanContract();

        await using (var seed = _fixture.CreateDbContext())
        {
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

        var paymentDate = contract1.StartDate.AddDays(1);

        var paymentAmount1 = contract1.RemainingAmount;
        var paymentAmount2 = contract2.RemainingAmount;

        Assert.True(paymentAmount1 > 0);
        Assert.True(paymentAmount2 > 0);

        // Act
        var result1 = contract1.RegisterPayment(
            paymentDate,
            paymentAmount1,
            paymentDate.ToUtcDateTimeOffset());

        var result2 = contract2.RegisterPayment(
            paymentDate,
            paymentAmount2,
            paymentDate.ToUtcDateTimeOffset());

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

    private static LoanContract CreateValidLoanContract()
    {
        var application = CreateApprovedLoanApplication();

        var startDate = application.ApprovedAt!.Value.AddDays(1);

        var result = LoanContract.CreateFromApprovedApplication(
            application,
            startDate.ToUtcDateOnly());

        Assert.True(result.IsSuccess, result.Error?.Message ?? result.Error?.Code);

        return result.Value!;
    }

    private static LoanApplication CreateApprovedLoanApplication()
    {
        var result = LoanApplication.Create(
            borrowerId: Guid.NewGuid(),
            termMonths: 12,
            requestedAmount: 100_000m,
            createdAt: new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            idempotencyKey:"abc");

        Assert.True(result.IsSuccess, result.Error?.Message ?? result.Error?.Code);

        var application = result.Value!;

        var submitResult = application.Submit(
            new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero));

        Assert.True(submitResult.IsSuccess, submitResult.Error?.Message ?? submitResult.Error?.Code);

        var approveResult = application.Approve(
            new DateTimeOffset(2026, 1, 3, 0, 0, 0, TimeSpan.Zero));

        Assert.True(approveResult.IsSuccess, approveResult.Error?.Message ?? approveResult.Error?.Code);

        return application;
    }
    
}

