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
        // Arrange
        await _fixture.ResetDatabaseAsync();

        var application = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();
    
        var firstContract = LoanContractBuilder
            .Active(application)
            .Build();

        var secondContract = LoanContractBuilder
            .Active(application)
            .WithStartDate(TestDates.ContractStartDate.AddDays(1))
            .Build();

        // 1. Сохраняем заявку и первый контракт в одном контексте
        await using (var seedContext = _fixture.CreateDbContext())
        {
            seedContext.LoanApplications.Add(application);
            seedContext.LoanContracts.Add(firstContract);
            await seedContext.SaveChangesAsync();
        } // Контекст уничтожается, Change Tracker чист

        // 2. Во втором (чистом) контексте добавляем только второй контракт
        await using var actContext = _fixture.CreateDbContext();
        actContext.LoanContracts.Add(secondContract);
    
        var unitOfWork = new UnitOfWork(actContext);

        // Act
        var result = await unitOfWork.SaveChangesAsync();

        // Assert
        Assert.True(result.IsFailed);

        Assert.Equal(
            LoanErrors.LoanContractAlreadyExists.Code,
            result.Error!.Code);

        Assert.Equal(
            LoanErrors.LoanContractAlreadyExists.Type,
            result.Error.Type);
    }
}