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
        // Arrange
        await _fixture.ResetDatabaseAsync();

        var createdAt = new DateTime(2026, 1, 1);
        var submittedAt = new DateTime(2026, 1, 2);
        var approvedAt = new DateTime(2026, 1, 3);
        var startDate = new DateTime(2026, 1, 4);

        var application = TestDataFactory.CreateApprovedApplication(
            createdAt,
            submittedAt,
            approvedAt,
            amount: 1200m,
            termMonths: 12);

        var contract = TestDataFactory.CreateContractFromApprovedApplication(
            application,
            startDate);

        await using (var dbContext = _fixture.CreateDbContext())
        {
            dbContext.LoanApplications.Add(application);
            dbContext.LoanContracts.Add(contract);

            await dbContext.SaveChangesAsync();
        }

        // Act
        await using var assertDbContext = _fixture.CreateDbContext();
        var repository = new LoanContractRepository(assertDbContext);

        var loadedContract = await repository.GetByIdAsync(contract.Id);

        // Assert
        Assert.NotNull(loadedContract);
        Assert.Equal(contract.Id, loadedContract.Id);
        Assert.Equal(12, loadedContract.ScheduleItems.Count);
        Assert.All(
            loadedContract.ScheduleItems,
            item => Assert.Equal(contract.Id, item.LoanContractId));

        Assert.Equal(1200m, loadedContract.TotalScheduledAmount);
        Assert.Empty(loadedContract.Payments);
    }
}