using LoanProcessing.Common;
using LoanProcessing.Infrastructure.Persistence;

namespace LoanProcessing.Infrastructure.Tests;

[Collection(InfrastructureTestCollection.Name)]
public class UnitOfWorkTests
{
    private readonly InfrastructureTestFixture _fixture;

    private readonly DateTimeOffset _createdAt = TestUtils.UtcDate(2026, 1, 1);
    private readonly DateTimeOffset _submittedAt = TestUtils.UtcDate(2026, 1, 2);
    private readonly DateTimeOffset _approvedAt = TestUtils.UtcDate(2026, 1, 3);
    private readonly DateOnly _startDate = TestUtils.UtcDate(2026, 1, 4).ToUtcDateOnly();

    public UnitOfWorkTests(InfrastructureTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task SaveChangesAsync_ShouldReturnConflict_WhenLoanApplicationUniqueIndexViolated()
    {
        // arrange
        await _fixture.ResetDatabaseAsync();

        var application = TestDataFactory.CreateApprovedApplication(
            _createdAt,
            _submittedAt,
            _approvedAt);

        var firstContract = TestDataFactory.CreateContractFromApprovedApplication(
            application,
            _startDate);

        var secondContract = TestDataFactory.CreateContractFromApprovedApplication(
            application,
            _startDate.AddDays(1));

        await using var dbContext = _fixture.CreateDbContext();

        dbContext.LoanApplications.Add(application);
        dbContext.LoanContracts.Add(firstContract);

        await dbContext.SaveChangesAsync();

        dbContext.LoanContracts.Add(secondContract);

        var unitOfWork = new UnitOfWork(dbContext);

        // act
        var result = await unitOfWork.SaveChangesAsync();

        // assert
        Assert.True(result.IsFailed);

        Assert.Equal(
            LoanErrors.LoanContractAlreadyExist.Code,
            result.Error!.Code);

        Assert.Equal(
            LoanErrors.LoanContractAlreadyExist.Type,
            result.Error.Type);
    }
}