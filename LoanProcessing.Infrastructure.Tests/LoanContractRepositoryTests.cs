using LoanProcessing.Domain.Contracts;
using LoanProcessing.Infrastructure.Constants;
using LoanProcessing.Infrastructure.Repositories;
using LoanProcessing.Infrastructure.Tests.Fixtures;
using LoanProcessing.Testing.Builders;
using LoanProcessing.Testing.Common;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LoanProcessing.Infrastructure.Tests;

[Collection(InfrastructureTestCollection.Name)]
public class LoanContractRepositoryTests
{
    private readonly InfrastructureTestFixture _fixture;

    public LoanContractRepositoryTests(InfrastructureTestFixture fixture)
    {
        _fixture = fixture;
    }
    
    #region Aggregate Rehydration (Mapping & Includes)
    [Fact]
    public async Task LoanContractRepository_AddAndGetById_LoadsContractWithScheduleItems()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();
        var application = LoanApplicationBuilder
              .Approved()
              .WithCreatedAt(TestTime.CreatedAt)
              .WithSubmittedAt(TestTime.SubmittedAt)
              .WithApprovedAt(TestTime.ApprovedAt)
              .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .Build();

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
        Assert.Equal(application.RequestedAmount, loadedContract.Amount);
        Assert.Equal(application.TermMonths, loadedContract.TermMonths);
        Assert.Equal(LoanContractStatus.Active, loadedContract.Status);
        Assert.Equal(application.TermMonths, loadedContract.ScheduleItems.Count);
        Assert.Equal(application.RequestedAmount, loadedContract.TotalScheduledAmount);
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
        const decimal amount = 100_000m;
        var paymentDate = TestDates.PaymentEffectiveDate;
        const decimal paymentAmount = 10_000m;
        await _fixture.ResetDatabaseAsync();
        var application = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .WithPayment(TestDates.PaymentEffectiveDate, paymentAmount, TestTime.PaymentRecordedAt)
            .Build();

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
        Assert.Equal(TestTime.PaymentRecordedAt, payment.RecordedAt);
        Assert.Equal(loadedContract.Id, payment.LoanContractId);
        Assert.NotEmpty(loadedContract.ScheduleItems);
    }
    
    [Fact]
    public async Task LoanContractRepository_GetById_LoadsFullAggregateForDomainOperations()
    {
        // Arrange
        const int termMonth = 12;
        const decimal amount = 100_000m;
        var paymentDate = TestDates.PaymentEffectiveDate;
        const decimal paymentAmount = 10_000m;
        await _fixture.ResetDatabaseAsync();
        var application = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .WithPayment(TestDates.PaymentEffectiveDate, paymentAmount, TestTime.PaymentRecordedAt)
            .Build();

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
        const decimal amount = 100_000m;
        const decimal paymentAmount = 10_000m;

       var firstDueDate = TestDates.PaymentEffectiveDate;

        var application = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .WithPayment(TestDates.PaymentEffectiveDate, paymentAmount, TestTime.PaymentRecordedAt)
            .Build();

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
        var payments = Assert.IsAssignableFrom<ICollection<Payment>>(
            loadedContract.Payments);

        Assert.True(payments.IsReadOnly);

        Assert.Throws<NotSupportedException>(
            () => payments.Clear());

        var scheduleItems =
            Assert.IsAssignableFrom<ICollection<PaymentScheduleItem>>(
                loadedContract.ScheduleItems);

        Assert.True(scheduleItems.IsReadOnly);

        Assert.Throws<NotSupportedException>(
            () => scheduleItems.Clear());
        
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

        var application = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .Build();

        await using (var dbContext = _fixture.CreateDbContext())
        {
            dbContext.LoanApplications.Add(application);
            dbContext.LoanContracts.Add(contract);

            await dbContext.SaveChangesAsync();
        }

        await using var assertDbContext = _fixture.CreateDbContext();
        var repository = new LoanContractQueryRepository(new FixtureDbContextFactory(_fixture));

        // Act
        var existsContract = await repository.GetByApplicationIdAsync(application.Id);

        // Assert
        Assert.NotNull(existsContract);
    }
    
    [Fact]
    public async Task GetByLoanApplicationIdAsync_ShouldReturnFalse_WhenContractDoesNotExist()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();

        await using var dbContext = _fixture.CreateDbContext();
        var repository = new LoanContractQueryRepository(new FixtureDbContextFactory(_fixture));

        // Act
        var existsContract = await repository.GetByApplicationIdAsync(Guid.NewGuid());
        

        // Assert
        Assert.Null(existsContract);
    }
    
    [Fact]
    public async Task GetByIdAsync_ShouldReturnContract_WhenContractExists()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();

        var application = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .Build();
        
        var application1 = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .WithRequestedAmount(5000)
            .Build();

        var contract1 = LoanContractBuilder
            .Active(application1)
            .Build();

        await using (var dbContext = _fixture.CreateDbContext())
        {
            dbContext.LoanApplications.Add(application);
            dbContext.LoanApplications.Add(application1);
            dbContext.LoanContracts.Add(contract);
            dbContext.LoanContracts.Add(contract1);

            await dbContext.SaveChangesAsync();
        }

        await using var assertDbContext = _fixture.CreateDbContext();
        var repository = new LoanContractRepository(assertDbContext);

        // Act
        var existsContract = await repository.GetByIdAsync(contract.Id);

        // Assert
        Assert.NotNull(existsContract);
    }
    
    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenContractDoesNotExists()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();

        var application = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .Build();
        
       

        await using (var dbContext = _fixture.CreateDbContext())
        {
            dbContext.LoanApplications.Add(application);
            dbContext.LoanContracts.Add(contract);
         

            await dbContext.SaveChangesAsync();
        }

        await using var assertDbContext = _fixture.CreateDbContext();
        var repository = new LoanContractRepository(assertDbContext);

        // Act
        var existsContract = await repository.GetByIdAsync(Guid.NewGuid());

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
        var application = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .Build();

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
            
        var entityType = assertDbContext.Model.FindEntityType(typeof(PaymentScheduleItem));
        Assert.NotNull(entityType);

        var schemaName = entityType.GetSchema();
        var tableName = entityType.GetTableName();

        // Формируем структуру запроса как обычную строку, а значения задаем через псевдонимы параметров
        var sql = $"""
                   insert into {schemaName}.{tableName}
                       ("Id", "LoanContractId", "InstallmentNumber", "DueDate", "AmountDue")
                   values
                       (@p0, @p1, @p2, @p3, @p4);
                   """;

        // Act
        var exception = await Assert.ThrowsAsync<PostgresException>(async () =>
        {
            await assertDbContext.Database.ExecuteSqlRawAsync(
                sql,
                Guid.NewGuid(),
                existingItem.LoanContractId,
                existingItem.InstallmentNumber,
                existingItem.DueDate.AddMonths(1),
                existingItem.AmountDue);
        });

        // Assert
        Assert.Equal(PostgresErrorCodes.UniqueViolation, exception.SqlState);
        Assert.Equal(
            "IX_payment_schedule_items_LoanContractId_InstallmentNumber",
            exception.ConstraintName);
    }
    
    [Fact]
    public async Task LoanContractConfiguration_ShouldRejectDuplicateLoanApplicationId()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();

        const int termMonths = 12;
        const decimal amount = 1200m;

        var application = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .Build();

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
                                                                            ("Id", "LoanApplicationId", "BorrowerId", "Amount", "TermMonths", "StartDate", "Status","Version")
                                                                        values
                                                                            ({Guid.NewGuid()},
                                                                             {application.Id},
                                                                             {application.BorrowerId},
                                                                             {amount},
                                                                             {termMonths},
                                                                             {TestDates.ContractStartDate.AddDays(1)},
                                                                             {"Active"},
                                                                             1);
                                                                        """);
        });

        // Assert
        Assert.Equal(PostgresErrorCodes.UniqueViolation, exception.SqlState);
        Assert.Equal(
            PersistenceConstraintNames.ContractPerApplication,
            exception.ConstraintName);
    }

    #endregion

    #region Cascades & Deletions
     [Fact]
    public async Task LoanContractConfiguration_DeleteContract_DeletesPaymentsAndScheduleItems()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();

        const int termMonths = 12;

        var application = LoanApplicationBuilder
            .Approved()
            
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .WithPayment(TestDates.PaymentEffectiveDate, 10_000m, TestTime.PaymentRecordedAt)
            .Build();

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