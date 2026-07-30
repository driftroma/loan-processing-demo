using LoanProcessing.Domain.Contracts;
using LoanProcessing.Infrastructure.Repositories;
using LoanProcessing.Infrastructure.Tests.Factories;
using LoanProcessing.Infrastructure.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LoanProcessing.Infrastructure.Tests;

[Collection(InfrastructureTestCollection.Name)]
public class LoanContractRepositoryTests
{
    private readonly InfrastructureTestFixture _fixture;
    private readonly DateTimeOffset _createdAt = TestUtils.UtcDate(2026, 1, 1);
    private readonly DateTimeOffset _submittedAt = TestUtils.UtcDate(2026, 1, 2);
    private readonly DateTimeOffset _approvedAt = TestUtils.UtcDate(2026, 1, 3);
    private readonly DateOnly _startDate = TestUtils.UtcDate(2026, 1, 4).ToUtcDateOnly();

    public LoanContractRepositoryTests(InfrastructureTestFixture fixture)
    {
        _fixture = fixture;
    }


    #region Aggregate Rehydration (Mapping & Includes)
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
            requestedAmount: amount,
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

        Assert.NotEmpty(loadedContract.ScheduleItems);
        Assert.Equal(1, firstScheduleItem.InstallmentNumber);
        Assert.Equal(loadedContract.StartDate.AddMonths(1), firstScheduleItem.DueDate);
        Assert.Equal(loadedContract.Id,firstScheduleItem.LoanContractId );
        Assert.Equal(loadedContract.ScheduleItems.Count, loadedContract.TermMonths);
        Assert.Equal(loadedContract.ScheduleItems.Sum(x => x.AmountDue), loadedContract.Amount);
    }
    
     [Fact]
    public async Task LoanContractRepository_AddAndGetById_LoadsContractWithPayments()
    {
        // Arrange
        const int termMonth = 12;
        const decimal amount = 1200m;
        var paymentDate = _startDate.AddMonths(1);
        const decimal paymentAmount = 100m;
        await _fixture.ResetDatabaseAsync();
        var application = TestDataFactory.CreateApprovedApplication(
            _createdAt,
            _submittedAt,
            _approvedAt,
            requestedAmount: amount,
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
        Assert.Equal(paymentDate, payment.EffectiveDate);
        Assert.Equal(loadedContract.Id, payment.LoanContractId);
        Assert.NotEmpty(loadedContract.ScheduleItems);
    }
    
    [Fact]
    public async Task LoanContractRepository_GetById_LoadsFullAggregateForDomainOperations()
    {
        // Arrange
        const int termMonth = 12;
        const decimal amount = 1200m;
        var paymentDate = _startDate.AddMonths(1);
        const decimal paymentAmount = 100m;
        await _fixture.ResetDatabaseAsync();
        var application = TestDataFactory.CreateApprovedApplication(
            _createdAt,
            _submittedAt,
            _approvedAt,
            requestedAmount: amount,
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
    
     [Fact]
    public async Task LoanContractMapping_WhenContractIsLoaded_CollectionsAreReadOnlyOutsideButRestoredByEf()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();

        const int termMonths = 12;
        const decimal amount = 1200m;
        const decimal paymentAmount = 100m;

       var firstDueDate = _startDate.AddMonths(1);

        var application = TestDataFactory.CreateApprovedApplication(
            _createdAt,
            _submittedAt,
            _approvedAt,
            requestedAmount: amount,
            termMonths: termMonths);

        var contract = TestDataFactory.CreateContractWithPaymentFromApprovedApplication(
            application,
            _startDate,
            paymentAmount,
            firstDueDate);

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
        Assert.Equal(termMonths, loadedContract.TermMonths);
        Assert.Equal(LoanContractStatus.Active, loadedContract.Status);
        
        Assert.NotEmpty(loadedContract.ScheduleItems);
        Assert.Equal(termMonths, loadedContract.ScheduleItems.Count);
        Assert.Equal(amount, loadedContract.TotalScheduledAmount);

        Assert.All(
            loadedContract.ScheduleItems,
            item => Assert.Equal(loadedContract.Id, item.LoanContractId));
        
        Assert.NotEmpty(loadedContract.Payments);

        var loadedPayment = Assert.Single(loadedContract.Payments);
        Assert.Equal(loadedContract.Id, loadedPayment.LoanContractId);
        Assert.Equal(paymentAmount, loadedPayment.Amount);
        Assert.Equal(firstDueDate, loadedPayment.EffectiveDate);

        // Коллекции read-only 
        Assert.IsAssignableFrom<IReadOnlyCollection<Payment>>(loadedContract.Payments);
        Assert.IsAssignableFrom<IReadOnlyCollection<PaymentScheduleItem>>(loadedContract.ScheduleItems);
        
        var debtResult = loadedContract.DebtOn(firstDueDate);

        Assert.True(debtResult.IsSuccess, debtResult.Message);
        Assert.Equal(0m, debtResult.Value);
    }
    #endregion

    #region Queries
    [Fact]
    public async Task GetByLoanApplicationIdAsync_ShouldReturnContract_WhenContractExists()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();

        var application = TestDataFactory.CreateApprovedApplication(
            _createdAt,
            _submittedAt,
            _approvedAt);

        var contract = TestDataFactory.CreateContractFromApprovedApplication(
            application,
            _startDate);

        await using (var dbContext = _fixture.CreateDbContext())
        {
            dbContext.LoanApplications.Add(application);
            dbContext.LoanContracts.Add(contract);

            await dbContext.SaveChangesAsync();
        }

        await using var assertDbContext = _fixture.CreateDbContext();
        var repository = new LoanContractRepository(assertDbContext);

        // Act
        var existsContract = await repository.GetByLoanApplicationIdAsync(application.Id);

        // Assert
        Assert.NotNull(existsContract);
    }
    
    [Fact]
    public async Task GetByLoanApplicationIdAsync_ShouldReturnNull_WhenContractDoesNotExist()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();

        await using var dbContext = _fixture.CreateDbContext();
        var repository = new LoanContractRepository(dbContext);

        // Act
        var existsContract = await repository.GetByLoanApplicationIdAsync(Guid.NewGuid());

        // Assert
        Assert.Null(existsContract);
    }
    

    #endregion

    #region Database Constraints (EF Configurations)

     [Fact]
    public async Task PaymentScheduleItemConfiguration_DuplicateInstallmentNumberForSameContract_ThrowsPostgresException()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();

        const int termMonths = 12;
        const decimal amount = 1200m;

        var application = TestDataFactory.CreateApprovedApplication(
            _createdAt,
            _submittedAt,
            _approvedAt,
            requestedAmount: amount,
            termMonths: termMonths);

        var contract = TestDataFactory.CreateContractFromApprovedApplication(
            application,
            _startDate);

        await using (var dbContext = _fixture.CreateDbContext())
        {
            dbContext.LoanApplications.Add(application);
            dbContext.LoanContracts.Add(contract);

            await dbContext.SaveChangesAsync();
        }

        await using var assertDbContext = _fixture.CreateDbContext();

        var existingItem = await assertDbContext.Set<PaymentScheduleItem>()
            .AsNoTracking()
            .FirstAsync(x => x.LoanContractId == contract.Id);

        // Act
        var exception = await Assert.ThrowsAsync<PostgresException>(async () =>
        {
            await assertDbContext.Database.ExecuteSqlInterpolatedAsync($"""
                                                                        insert into loans.payment_schedule_items
                                                                            ("Id", "LoanContractId", "InstallmentNumber", "DueDate", "AmountDue")
                                                                        values
                                                                            ({Guid.NewGuid()},
                                                                             {existingItem.LoanContractId},
                                                                             {existingItem.InstallmentNumber},
                                                                             {existingItem.DueDate.AddMonths(1)},
                                                                             {existingItem.AmountDue});
                                                                        """);
        });

        // Assert
        Assert.Equal(PostgresErrorCodes.UniqueViolation, exception.SqlState);
    }
    
    [Fact]
    public async Task LoanContractConfiguration_ShouldRejectDuplicateLoanApplicationId()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();

        const int termMonths = 12;
        const decimal amount = 1200m;

        var application = TestDataFactory.CreateApprovedApplication(
            _createdAt,
            _submittedAt,
            _approvedAt,
            requestedAmount: amount,
            termMonths: termMonths);

        var contract = TestDataFactory.CreateContractFromApprovedApplication(
            application,
            _startDate);

        await using (var dbContext = _fixture.CreateDbContext())
        {
            dbContext.LoanApplications.Add(application);
            dbContext.LoanContracts.Add(contract);

            await dbContext.SaveChangesAsync();
        }

        await using var assertDbContext = _fixture.CreateDbContext();

        // Act
        var exception = await Assert.ThrowsAsync<PostgresException>(async () =>
        {
            await assertDbContext.Database.ExecuteSqlInterpolatedAsync($"""
                                                                        insert into loans.loan_contracts
                                                                            ("Id", "LoanApplicationId", "BorrowerId", "Amount", "TermMonths", "StartDate", "Status")
                                                                        values
                                                                            ({Guid.NewGuid()},
                                                                             {application.Id},
                                                                             {application.BorrowerId},
                                                                             {amount},
                                                                             {termMonths},
                                                                             {_startDate.AddDays(1)},
                                                                             {"Active"});
                                                                        """);
        });

        // Assert
        Assert.Equal(PostgresErrorCodes.UniqueViolation, exception.SqlState);
    }

    #endregion

    #region Cascades & Deletions
     [Fact]
    public async Task LoanContractConfiguration_DeleteContract_DeletesPaymentsAndScheduleItems()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();

        const int termMonths = 12;
        const decimal amount = 1200m;
        const decimal paymentAmount = 100m;

        var paymentDate = _startDate.AddMonths(1);

        var application = TestDataFactory.CreateApprovedApplication(
            _createdAt,
            _submittedAt,
            _approvedAt,
            requestedAmount: amount,
            termMonths: termMonths);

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

        await using (var checkDbContext = _fixture.CreateDbContext())
        {
            var scheduleItemsCount = await checkDbContext
                .Set<PaymentScheduleItem>()
                .CountAsync(x => x.LoanContractId == contract.Id);

            var paymentsCount = await checkDbContext
                .Set<Payment>()
                .CountAsync(x => x.LoanContractId == contract.Id);

            Assert.Equal(termMonths, scheduleItemsCount);
            Assert.Equal(1, paymentsCount);
        }

        // Act
        await using (var actDbContext = _fixture.CreateDbContext())
        {
            await actDbContext.LoanContracts
                .Where(x => x.Id == contract.Id)
                .ExecuteDeleteAsync();
        }

        // Assert
        await using (var assertDbContext = _fixture.CreateDbContext())
        {
            var contractExists = await assertDbContext.LoanContracts
                .AnyAsync(x => x.Id == contract.Id);

            var scheduleItemsCount = await assertDbContext
                .Set<PaymentScheduleItem>()
                .CountAsync(x => x.LoanContractId == contract.Id);

            var paymentsCount = await assertDbContext
                .Set<Payment>()
                .CountAsync(x => x.LoanContractId == contract.Id);

            Assert.False(contractExists);
            Assert.Equal(0, scheduleItemsCount);
            Assert.Equal(0, paymentsCount);
        }
    }
    
    #endregion
    
   
}