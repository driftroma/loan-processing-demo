using LoanProcessing.Infrastructure.Tests.Fixtures;
using LoanProcessing.Testing.Builders;
using LoanProcessing.Testing.Common;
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
            TestTime.PaymentRecordedAt);

        var result2 = contract2.RegisterPayment(
            TestDates.PaymentEffectiveDate,
            paymentAmount2,
            TestTime.PaymentRecordedAt);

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
}

