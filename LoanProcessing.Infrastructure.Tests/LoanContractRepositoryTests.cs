using LoanProcessing.Domain.Contracts;
using LoanProcessing.Infrastructure.Repositories;

namespace LoanProcessing.Infrastructure.Tests;

[Collection(InfrastructureTestCollection.Name)]
public class LoanContractRepositoryTests
{
    private readonly InfrastructureTestFixture _fixture;
    private readonly DateTime _createdAt = TestUtils.UtcDate(2026, 1, 1);
    private readonly DateTime _submittedAt = TestUtils.UtcDate(2026, 1, 2);
    private readonly DateTime _approvedAt = TestUtils.UtcDate(2026, 1, 3);
    private readonly DateTime _startDate = TestUtils.UtcDate(2026, 1, 4);

    public LoanContractRepositoryTests(InfrastructureTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task AddAndGetById_LoadsContractWithScheduleItems()
    {
        // Arrange
        const int termMonth = 12;
        const decimal amount = 1200m;
        await _fixture.ResetDatabaseAsync();
        var application = TestDataFactory.CreateApprovedApplication(
            _createdAt,
            _submittedAt,
            _approvedAt,
            amount: amount,
            termMonths: termMonth);

        var contract = TestDataFactory.CreateContractFromApprovedApplication(
            application,
            _startDate);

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
        Assert.Equal(application.Id, loadedContract.LoanApplicationId);
        Assert.Equal(application.BorrowerId, loadedContract.BorrowerId);
        Assert.Equal(amount, loadedContract.Amount);
        Assert.Equal(termMonth, loadedContract.TermMonths);
        Assert.Equal(LoanContractStatus.Active, loadedContract.Status);

        Assert.Equal(termMonth, loadedContract.ScheduleItems.Count);
        Assert.Equal(amount, loadedContract.TotalScheduledAmount);

        Assert.All(
            loadedContract.ScheduleItems,
            item => Assert.Equal(loadedContract.Id, item.LoanContractId));

        Assert.Empty(loadedContract.Payments);
    }
}