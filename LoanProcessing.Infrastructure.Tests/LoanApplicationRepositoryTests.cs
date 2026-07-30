using LoanProcessing.Domain.Applications;
using LoanProcessing.Infrastructure.Persistence;
using LoanProcessing.Infrastructure.Repositories;
using LoanProcessing.Infrastructure.Tests.Factories;
using LoanProcessing.Infrastructure.Tests.Fixtures;

namespace LoanProcessing.Infrastructure.Tests;

[Collection(InfrastructureTestCollection.Name)]
public class LoanApplicationRepositoryTests
{
    private readonly InfrastructureTestFixture _fixture;
    private readonly DateTimeOffset _createdAt = TestUtils.UtcDate(2026, 1, 1);

    public LoanApplicationRepositoryTests(InfrastructureTestFixture fixture)
    {
        _fixture = fixture;
    }

    #region Queries
    [Fact]
    public async Task LoanApplicationRepository_GetById_WhenApplicationDoesNotExist_ReturnsNull()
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
    

    #endregion

    #region Persistence & UnitOfWork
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
            var token = CancellationToken.None;
            var uOfWork = new UnitOfWork(actDbContext);
            var repository = new LoanApplicationRepository(actDbContext);
            var loanApplication = await repository.GetByIdAsync(application.Id);
            Assert.NotNull(loanApplication);
            var submitResult = loanApplication.Submit(submittedDate);
            Assert.True(submitResult.IsSuccess, submitResult.Message);
            await uOfWork.SaveChangesAsync(token);
        }

        // Assert
        await using (var assertDbContext = _fixture.CreateDbContext())
        {
            var repository = new LoanApplicationRepository(assertDbContext);
            var loanApplication = await repository.GetByIdAsync(application.Id);
            Assert.NotNull(loanApplication);
            Assert.Equal(LoanApplicationStatus.Submitted, loanApplication.Status);
            Assert.Equal(submittedDate, loanApplication.SubmittedAt);
        }
    }

    [Fact]
    public async Task LoanApplicationRepository_AddAndGetById_ReturnsSavedApplication()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();

        var application = TestDataFactory.CreateDraftApplication(_createdAt);

        await using (var dbContext = _fixture.CreateDbContext())
        {
            var repository = new LoanApplicationRepository(dbContext);

            await repository.AddAsync(application);
            await dbContext.SaveChangesAsync();
        }

        // Act
        await using var assertDbContext = _fixture.CreateDbContext();
        var assertRepository = new LoanApplicationRepository(assertDbContext);

        var loadedApplication = await assertRepository.GetByIdAsync(application.Id);

        // Assert
        Assert.NotNull(loadedApplication);
        Assert.Equal(application.Id, loadedApplication.Id);
        Assert.Equal(application.BorrowerId, loadedApplication.BorrowerId);
        Assert.Equal(application.RequestedAmount, loadedApplication.RequestedAmount);
        Assert.Equal(application.TermMonths, loadedApplication.TermMonths);
        Assert.Equal(LoanApplicationStatus.Draft, loadedApplication.Status);
        Assert.Equal(_createdAt, loadedApplication.CreatedAt);
    }
    

    #endregion
    
}