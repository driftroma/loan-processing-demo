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
            paymentAmount: amount,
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
    
    [Fact]
    public async Task LoanContractRepository_AddAndGetById_LoadsContractWithScheduleItems()
    {
        // Arrange
        const int termMonth = 12;
        const decimal amount = 1200m;
        await _fixture.ResetDatabaseAsync();
        var application = TestDataFactory.CreateApprovedApplication(
            _createdAt,
            _submittedAt,
            _approvedAt,
            paymentAmount: amount,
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
        Assert.NotEmpty(loadedContract.ScheduleItems);
        Assert.All(
            loadedContract.ScheduleItems,
            item => Assert.Equal(loadedContract.Id, item.LoanContractId));

        Assert.Empty(loadedContract.Payments);
       
        var firstScheduleItem = loadedContract.ScheduleItems.First(x=>x.InstallmentNumber == 1);
        var amountCalculated = Math.Round(loadedContract.Amount / loadedContract.TermMonths, 2,
            MidpointRounding.AwayFromZero);
        Assert.Equal(firstScheduleItem.AmountDue, amountCalculated);
        var scheduleItemsWithoutLast = loadedContract.ScheduleItems
            .Where(x=>x.InstallmentNumber <  loadedContract.TermMonths)
            .ToList();
 
        Assert.All(
            scheduleItemsWithoutLast,
            item => Assert.Equal(item.AmountDue,amountCalculated ));
        var lastScheduleItem = loadedContract.ScheduleItems.First(x=>x.InstallmentNumber ==  loadedContract.TermMonths);
        var sumAmountWithoutLastScheduleItem = scheduleItemsWithoutLast.Sum(x=>x.AmountDue);
        Assert.NotEmpty(loadedContract.ScheduleItems);
        Assert.Equal(1, firstScheduleItem.InstallmentNumber);
        Assert.Equal(loadedContract.StartDate.AddMonths(1), firstScheduleItem.DueDate);
        Assert.Equal(loadedContract.Id,firstScheduleItem.LoanContractId );
        Assert.Equal(firstScheduleItem.AmountDue, amountCalculated);
        Assert.Equal(sumAmountWithoutLastScheduleItem, amountCalculated * (loadedContract.TermMonths - 1));
        Assert.Equal(lastScheduleItem.AmountDue, loadedContract.Amount - sumAmountWithoutLastScheduleItem );
        Assert.Equal(loadedContract.ScheduleItems.Count, loadedContract.TermMonths);
        Assert.Equal(loadedContract.ScheduleItems.Sum(x => x.AmountDue), loadedContract.Amount);
    }
    
      [Fact]
    public async Task LoanContractRepository_AddAndGetById_LoadsContractWithPayments()
    {
        // Arrange
        const int termMonth = 12;
        const decimal amount = 1200m;
        var paymentDate = _startDate.AddDays(1);
        const decimal paymentAmount = 100m;
        await _fixture.ResetDatabaseAsync();
        var application = TestDataFactory.CreateApprovedApplication(
            _createdAt,
            _submittedAt,
            _approvedAt,
            paymentAmount: amount,
            termMonths: termMonth);

        var contract = TestDataFactory.CreateContractWithPaymentFromApprovedApplication(
            application,
            _startDate,
            paymentAmount,
            paymentDate);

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
        Assert.NotEmpty(loadedContract.Payments);
        Assert.Single(loadedContract.Payments);
        var payment = loadedContract.Payments.First();
        Assert.Equal(amount, loadedContract.TotalScheduledAmount);
        Assert.Equal(paymentAmount, payment.Amount);
        Assert.Equal(paymentDate, payment.PaidAt);
        Assert.Equal(loadedContract.Id, payment.LoanContractId);
        Assert.NotEmpty(loadedContract.ScheduleItems);
    }
    
      [Fact]
    public async Task LoanContractRepository_GetById_LoadsFullAggregateForDomainOperations()
    {
        // Arrange
        const int termMonth = 12;
        const decimal amount = 1200m;
        var paymentDate = _startDate.AddDays(1);
        const decimal paymentAmount = 100m;
        await _fixture.ResetDatabaseAsync();
        var application = TestDataFactory.CreateApprovedApplication(
            _createdAt,
            _submittedAt,
            _approvedAt,
            paymentAmount: amount,
            termMonths: termMonth);

        var contract = TestDataFactory.CreateContractWithPaymentFromApprovedApplication(
            application,
            _startDate,
            paymentAmount,
            paymentDate);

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
        Assert.NotNull(loadedContract);
        var debtResult = loadedContract.DebtOn(paymentDate);
        var debt = debtResult.Value;
        Assert.True(debtResult.IsSuccess);
        // Assert
       
        Assert.Equal(contract.Id, loadedContract.Id);
        Assert.Equal(application.Id, loadedContract.LoanApplicationId);
        Assert.Equal(application.BorrowerId, loadedContract.BorrowerId);
        Assert.Equal(amount, loadedContract.Amount);
        Assert.Equal(termMonth, loadedContract.TermMonths);
        Assert.Equal(LoanContractStatus.Active, loadedContract.Status);
        Assert.Equal(termMonth, loadedContract.ScheduleItems.Count);
        Assert.Equal(amount, loadedContract.TotalScheduledAmount);
        Assert.NotEmpty(loadedContract.Payments);
        Assert.Single(loadedContract.Payments);
        Assert.NotEmpty(loadedContract.ScheduleItems);
        Assert.Equal(0 , debt);
    }
    
      
}