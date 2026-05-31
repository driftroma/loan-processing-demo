using LoanProcessing.Infrastructure.Repositories;

namespace LoanProcessing.Infrastructure.Tests;

[Collection(InfrastructureTestCollection.Name)]
public class LoanContractRepositoryTests
{
    private readonly InfrastructureTestFixture _fixture;

    public LoanContractRepositoryTests(InfrastructureTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task AddAndGetById_LoadsContractWithScheduleItems()
    {
        var createdAt = TestClock.UtcDate(2026, 1, 1);
        var submittedAt = TestClock.UtcDate(2026, 1, 2);
        var approvedAt = TestClock.UtcDate(2026, 1, 3);
        var startDate = TestClock.UtcDate(2026, 1, 4);
        await using var dbContext = _fixture.CreateDbContext();

        var application = TestDataFactory.CreateApprovedApplication(
            createdAt,
            submittedAt,
            approvedAt,
            amount: 1200m,
            termMonths: 12);

        var contract = TestDataFactory.CreateContractFromApprovedApplication(
            application,
            startDate);

        dbContext.LoanApplications.Add(application);
        dbContext.LoanContracts.Add(contract);

        await dbContext.SaveChangesAsync();

        await using var assertDbContext = _fixture.CreateDbContext();
        var repository = new LoanContractRepository(assertDbContext);

        var loadedContract = await repository.GetByIdAsync(contract.Id);

        Assert.NotNull(loadedContract);
        Assert.Equal(12, loadedContract.ScheduleItems.Count);
        Assert.Equal(1200m, loadedContract.TotalScheduledAmount);
    }
    
    public static class TestClock
    {
        public static DateTime UtcDate(int year, int month, int day)
        {
            return new DateTime(
                year,
                month,
                day,
                0,
                0,
                0,
                DateTimeKind.Utc);
        }
    }
}