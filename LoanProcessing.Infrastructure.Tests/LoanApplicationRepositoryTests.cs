using LoanProcessing.Domain.Applications;
using LoanProcessing.Infrastructure.Persistence;
using LoanProcessing.Infrastructure.Repositories;
using LoanProcessing.Infrastructure.Tests.Fixtures;
using LoanProcessing.Testing.Builders;
using LoanProcessing.Testing.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace LoanProcessing.Infrastructure.Tests;

[Collection(InfrastructureTestCollection.Name)]
public class LoanApplicationRepositoryTests
{
    private readonly InfrastructureTestFixture _fixture;
    private static readonly ILogger<UnitOfWork> UnitOfWorkLogger =
        NullLogger<UnitOfWork>.Instance;

    public LoanApplicationRepositoryTests(InfrastructureTestFixture fixture)
    {
        _fixture = fixture;
    }

    #region Queries
    [Fact]
    public async Task LoanApplicationRepository_GetById_WhenApplicationExist_LoanApplicationIsReturned()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();
        var first = LoanApplicationBuilder.Draft().Build();
        var target = LoanApplicationBuilder.Draft().Build();

        // Act
        await using var dbContext = _fixture.CreateDbContext();
        var repository = new LoanApplicationRepository(dbContext);
        
        dbContext.LoanApplications.AddRange(first, target);
        await dbContext.SaveChangesAsync();

        var loaded = await repository.GetByIdAsync(target.Id);

        Assert.NotNull(loaded);
        Assert.Equal(target.Id, loaded.Id);
    }
    
    [Fact]
    public async Task LoanApplicationRepository_GetById_WhenApplicationDoesNotExist_NullReturned()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();
        var firstApplication = LoanApplicationBuilder.Draft().Build();

        // Act
        await using var dbContext = _fixture.CreateDbContext();
        dbContext.LoanApplications.Add(firstApplication);
        var repository = new LoanApplicationRepository(dbContext);
        
        await dbContext.SaveChangesAsync();

        var loaded =
            await repository.GetByIdAsync(Guid.NewGuid());

        Assert.Null(loaded);
    }
    

    #endregion

    #region Persistence & UnitOfWork
    [Fact]
    public async Task UnitOfWork_SaveChanges_PersistsTrackedChanges()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();
        var submittedDate = TestTime.CreatedAt.AddDays(1);
        var application = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(TestTime.CreatedAt)
            .Build();

        await using (var dbContext = _fixture.CreateDbContext())
        {
            dbContext.LoanApplications.Add(application);
            await dbContext.SaveChangesAsync();
        }

        // Act
        await using (var actDbContext = _fixture.CreateDbContext())
        {
            var token = CancellationToken.None;
            var uOfWork = new UnitOfWork(actDbContext, UnitOfWorkLogger);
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

        var application = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(TestTime.CreatedAt)
            .Build();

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
        Assert.Equal(TestTime.CreatedAt, loadedApplication.CreatedAt);
    }
    
    [Fact]
    public async Task Save_WhenDuplicateIdempotencyKey_ShouldFailWithUniqueConstraint()
    {
        await _fixture.ResetDatabaseAsync();
        await using var context = _fixture.CreateDbContext();
        var borrowerId = Guid.NewGuid();
        var first =
            LoanApplicationBuilder
                .Draft()
                .WithBorrowerId(borrowerId)
                .WithIdempotencyKey("abc")
                .Build();

        var second =
            LoanApplicationBuilder
                .Draft()
                .WithBorrowerId(borrowerId)
                .WithIdempotencyKey("abc")
                .Build();


        context.Add(first);
        await context.SaveChangesAsync();


        context.Add(second);


        var exception =
            await Assert.ThrowsAsync<DbUpdateException>(
                () => context.SaveChangesAsync());


        Assert.Contains(
            "unique",
            exception.InnerException?.Message,
            StringComparison.OrdinalIgnoreCase);
    }
    
    
    [Fact]
    public async Task Approve_WhenConcurrentUpdate_ShouldFailForSecondContext()
    {
        var borrowerId = Guid.NewGuid();

        var application =
            LoanApplicationBuilder
                .Submitted()
                .WithBorrowerId(borrowerId)
                .WithIdempotencyKey("abc")
                .Build();


        await using (var seedContext = _fixture.CreateDbContext())
        {
            seedContext.Add(application);
            await seedContext.SaveChangesAsync();
        }


        await using var context1 = _fixture.CreateDbContext();
        await using var context2 = _fixture.CreateDbContext();


        var app1 =
            await context1.LoanApplications
                .SingleAsync(x => x.Id == application.Id);


        var app2 =
            await context2.LoanApplications
                .SingleAsync(x => x.Id == application.Id);


        // оба имеют Version = 1


        app1.Approve(TestTime.ApprovedAt);

        app2.Approve(TestTime.ApprovedAt);


        await context1.SaveChangesAsync();


        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => context2.SaveChangesAsync());
    }
    

    #endregion
    
}