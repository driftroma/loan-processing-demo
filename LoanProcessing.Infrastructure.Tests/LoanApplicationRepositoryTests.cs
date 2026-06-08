using LoanProcessing.Domain.Applications;
using LoanProcessing.Infrastructure.Persistence;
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
    
    [Fact]
    public async Task UnitOfWork_SaveChanges_PersistsTrackedChanges()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();
        var submittedDate = _createdAt.AddDays(1);
        var application = TestDataFactory.CreateDraftApplication(
            _createdAt);
       
        await using (var dbContext = _fixture.CreateDbContext())
        {
            dbContext.LoanApplications.Add(application);
            await dbContext.SaveChangesAsync();
        }
        
        // Act
        await using (var actDbContext = _fixture.CreateDbContext())
        {
            var cts = new CancellationTokenSource();
            var token =  cts.Token;
            var uOfWork = new UnitOfWork(actDbContext);
            var repository = new LoanApplicationRepository(actDbContext);
            var loanApplication = await repository.GetByIdAsync(application.Id);
            Assert.NotNull(loanApplication);
            loanApplication.Submit(submittedDate);
            await uOfWork.SaveChangesAsync(token);
        }
        
        // Assert
        await using (var assertDbContext = _fixture.CreateDbContext())
        {
        
            var repository = new LoanApplicationRepository(assertDbContext);
            var loanApplication = await repository.GetByIdAsync(application.Id);
            Assert.NotNull(loanApplication);
            Assert.Equal(LoanApplicationStatus.Submitted ,loanApplication.Status);
            Assert.Equal(submittedDate ,loanApplication.SubmittedAt);
        }
    }
}