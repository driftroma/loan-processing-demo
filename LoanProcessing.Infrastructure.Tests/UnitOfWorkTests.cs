using LoanProcessing.Common;
using LoanProcessing.Infrastructure.Persistence;
using LoanProcessing.Infrastructure.Tests.Fixtures;
using LoanProcessing.Testing.Builders;
using LoanProcessing.Testing.Common;

namespace LoanProcessing.Infrastructure.Tests;

[Collection(InfrastructureTestCollection.Name)]
public class UnitOfWorkTests
{
    private readonly InfrastructureTestFixture _fixture;
    
    public UnitOfWorkTests(InfrastructureTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task SaveChangesAsync_ShouldReturnConflict_WhenLoanApplicationAlreadyHasContract()
    {
        // arrange
        await _fixture.ResetDatabaseAsync();

        var application = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();

        var firstContract = LoanContractBuilder
            .Active()
            .WithApplication(application)
            .Build();

        var secondContract = LoanContractBuilder
            .Active()
            .WithApplication(application)
            .WithStartDate(TestDates.ContractStartDate.AddDays(1))
            .Build();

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
            LoanErrors.LoanContractAlreadyExists.Code,
            result.Error!.Code);

        Assert.Equal(
            LoanErrors.LoanContractAlreadyExists.Type,
            result.Error.Type);
    }
}