using LoanProcessing.Infrastructure.Repositories;

namespace LoanProcessing.Infrastructure.Tests;

[Collection(InfrastructureTestCollection.Name)]
public class LoanApplicationRepositoryTests
{
    private readonly InfrastructureTestFixture _fixture;
    private readonly DateTime _createdAt = TestUtils.UtcDate(2026, 1, 1);
    private readonly DateTime _submittedAt = TestUtils.UtcDate(2026, 1, 2);
    private readonly DateTime _approvedAt = TestUtils.UtcDate(2026, 1, 3);
    private readonly DateTime _startDate = TestUtils.UtcDate(2026, 1, 4);

    public LoanApplicationRepositoryTests(InfrastructureTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task LoanApplicationRepository_GetById_WhenApplicationDoesNotExist_ReturnsNull ()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();
        
        // Act
        await using var assertDbContext = _fixture.CreateDbContext();
        var repository = new LoanApplicationRepository(assertDbContext);
        var loadedApplication = await repository.GetByIdAsync(Guid.Empty);
        
        // Assert
        Assert.Null(loadedApplication);
    }
}