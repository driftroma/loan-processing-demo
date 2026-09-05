using LoanProcessing.Application.Common;
using LoanProcessing.Application.LoanContracts;
using LoanProcessing.Application.LoanContracts.enums;
using LoanProcessing.Application.LoanContracts.Queries;
using LoanProcessing.Application.Tests.Fake;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;
using LoanProcessing.Domain.Limits;
using LoanProcessing.Testing.Builders;
using LoanProcessing.Testing.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace LoanProcessing.Application.Tests;

public class LoanContractHandlerTests
{
    private static readonly ILogger<LoanContractHandler> UnitOfWorkLogger =
        NullLogger<LoanContractHandler>.Instance;
    
    #region CreateContract
     [Fact]
    public async Task CreateFromApplicationAsync_ShouldCreateContract_WhenApplicationApproved()
    {
        //arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.LoanContractCreated);
        
        var loanApplication =  LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();

        await context.Applications.AddAsync(loanApplication);
        var createContractCommand = new CreateLoanContractCommand(
            LoanApplicationId: loanApplication.Id,
            StartDate: TestDates.ContractStartDate);
        //act
        var createContractResult = await context.Sut.CreateFromApplicationAsync(createContractCommand);
        Assert.True(createContractResult.IsSuccess, createContractResult.Error?.Message);
        var storedContract = context.Contracts.Items.Single();
        //assert
        Assert.NotEqual(Guid.Empty,createContractResult.Value );
        Assert.Equal(TestDates.ContractStartDate, storedContract.StartDate);
        Assert.Equal(loanApplication.BorrowerId, storedContract.BorrowerId);
        Assert.Equal(loanApplication.RequestedAmount, storedContract.Amount);
        Assert.Equal(loanApplication.TermMonths, storedContract.TermMonths);
        Assert.Equal(LoanContractStatus.Active, storedContract.Status);
        Assert.Equal(storedContract.TermMonths,storedContract.ScheduleItems.Count);
        Assert.Equal(1, context.UnitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task CreateFromApplicationAsync_ShouldCreateContract_AndMarkApplicationAsContractCreated()
{
    // Arrange
    var context = new LoanContractHandlerTestContext(
        TestTime.LoanContractCreated);
    

    var application = LoanApplicationBuilder.Approved()
        .WithCreatedAt(TestTime.CreatedAt)
        .WithSubmittedAt(TestTime.SubmittedAt)
        .WithApprovedAt(TestTime.ApprovedAt)
        .Build();

    await context.Applications.AddAsync(application);
    
    var command = new CreateLoanContractCommand(
        application.Id,
        TestDates.ContractStartDate);

    // Act
    var result = await context.Sut.CreateFromApplicationAsync(command);

    // Assert
    Assert.True(result.IsSuccess, result.Message);

    var updatedApplication = await context.Applications.GetByIdAsync(application.Id);

    Assert.NotNull(updatedApplication);
    Assert.Equal(LoanApplicationStatus.ContractCreated, updatedApplication.Status);
    var createdApplication = Assert.Single(context.Applications.Items);
    Assert.Equal(application.Id, createdApplication.Id);
    Assert.Equal(application.BorrowerId, createdApplication.BorrowerId);
    Assert.Equal(application.RequestedAmount, createdApplication.RequestedAmount);
    Assert.Equal(application.TermMonths, createdApplication.TermMonths);

    Assert.Equal(1, context.UnitOfWork.SaveChangesCallCount);
}
    
    [Fact]
    public async Task CreateFromApplicationAsync_ShouldReturnConflict_WhenSaveChangesReturnsDuplicateContractError()
    {
        // arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.LoanContractCreated);
        context.UnitOfWork.SaveResult = Result.Failed(LoanErrors.LoanContractAlreadyExists);
        
        
        var application = LoanApplicationBuilder.Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();
        
        await context.Applications.AddAsync(application);
       
        var command = new CreateLoanContractCommand(
            LoanApplicationId: application.Id,
            StartDate: TestDates.ContractStartDate);

        // act
        var result = await context.Sut.CreateFromApplicationAsync(command);

        // assert
        Assert.True(result.IsFailed);

        Assert.Equal(
            LoanErrors.LoanContractAlreadyExists.Code,
            result.Error!.Code);

        Assert.Equal(
            LoanErrors.LoanContractAlreadyExists.Type,
            result.Error.Type);

        Assert.Equal(1, context.UnitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task CreateFromApplicationAsync_ShouldFail_WhenContractAlreadyExistsForApplication()
    {
        // Arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.LoanContractCreated);
        
        var application = LoanApplicationBuilder.Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();
        
        Assert.NotNull(application.ApprovedAt);

        var existingContractResult = LoanContract.CreateFromApprovedApplication(
            application,
            TestDates.ContractStartDate);

        Assert.True(existingContractResult.IsSuccess, existingContractResult.Message);

        var existingContract = existingContractResult.Value!;

        await context.Applications.AddAsync(application);
        await context.Contracts.AddAsync(existingContract);

        var command = new CreateLoanContractCommand(
            application.Id,
            TestDates.ContractStartDate);

        // Act
        var result = await context.Sut.CreateFromApplicationAsync(command);

        // Assert
        Assert.True(result.IsFailed);
        Assert.Equal(LoanErrors.LoanContractAlreadyExists.Code, result.Error!.Code);

        Assert.Single(context.Applications.Items);
        Assert.Equal(0, context.UnitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task CreateFromApplicationAsync_ShouldFail_WhenApplicationNotFound()
    {
        //arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.LoanContractCreated);
        
        
        var createContractCommand = new CreateLoanContractCommand(
            LoanApplicationId: Guid.NewGuid(),
            StartDate: TestDates.ContractStartDate);
        //act
        var createContractResult = await context.Sut.CreateFromApplicationAsync(createContractCommand);
        //assert
        Assert.True(createContractResult.IsFailed);
        Assert.Empty(context.Applications.Items);
        Assert.Equal(NotFoundErrors.LoanApplicationNotFound.Code, createContractResult.Error.Code);
        Assert.Equal(NotFoundErrors.LoanApplicationNotFound.Type, createContractResult.Error.Type);
        Assert.Equal(0, context.UnitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task CreateFromApplicationAsync_ShouldReturnDomainError_WhenApplicationNotApproved()
    {
        //arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.LoanContractCreated);
        
        var loanApplication =  LoanApplicationBuilder
            .Submitted()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .Build();
       
        await context.Applications.AddAsync(loanApplication);
        var createContractCommand = new CreateLoanContractCommand(
            LoanApplicationId: loanApplication.Id,
            StartDate: TestDates.ContractStartDate);
        //act
        var createContractResult = await context.Sut.CreateFromApplicationAsync(createContractCommand);

        //assert
        Assert.True(createContractResult.IsFailed);
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid.Code,createContractResult.Error.Code);
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid.Type,createContractResult.Error.Type);
        Assert.Equal(0, context.UnitOfWork.SaveChangesCallCount);
    }

    #endregion

    #region RegisterPayment
    [Fact]
    public async Task RegisterPaymentAsync_WhenPaymentIsValid_AddsPaymentAndSaves()
    {
        
        // arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.PaymentRecordedAt);
        
        const string idempotencyToken = "abc";

        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .Build();

        await context.Contracts.AddAsync(contract);

        
        var command = new RegisterPaymentCommand(
            contract.Id,
            TestDates.PaymentEffectiveDate,
            1_000m,
            idempotencyToken
            );
        
        // Act
        var result =
            await context.Sut.RegisterPaymentAsync(command);
        
        // Assert
        Assert.True(result.IsSuccess, result.Message);
        var payment = Assert.Single(contract.Payments);
        Assert.Equal(1_000m, payment.Amount);
        Assert.Equal(context.Clock.UtcNow, payment.RecordedAt);
        Assert.Equal(1, context.UnitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task  RegisterPayment_WithFullyPaid_AddsPayment()
    {
        // Arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.PaymentRecordedAt);
        
        const string idempotencyToken = "abc";
       
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .Build();

        await context.Contracts.AddAsync(contract);
        
        var command = new RegisterPaymentCommand(
            contract.Id,
            TestDates.PaymentEffectiveDate,
            12_000m,
            idempotencyToken);

        var result =
            await context.Sut.RegisterPaymentAsync(command);

        Assert.True(result.IsSuccess, result.Message);

        var payment = Assert.Single(contract.Payments);
        Assert.Equal(12_000m, payment.Amount);
        Assert.Equal(context.Clock.UtcNow, payment.RecordedAt);

        Assert.Equal(1, context.UnitOfWork.SaveChangesCallCount);
        Assert.Equal(0, contract.RemainingAmount);
    }
    
    [Fact]
    public async Task RegisterPaymentAsync_ShouldFail_WhenContractNotFound()
    {
        //arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.PaymentRecordedAt);
        
       
        const string idempotencyToken = "abc";
        
        var registerPaymentCommand = new RegisterPaymentCommand(
            LoanContractId: Guid.NewGuid(),
            EffectiveDate:TestDates.PaymentEffectiveDate,
            Amount:1000,
            idempotencyToken);
        //act
        var registerPaymentResult = await context.Sut.RegisterPaymentAsync(registerPaymentCommand);
        //assert
        Assert.True(registerPaymentResult.IsFailed);
        Assert.Equal(NotFoundErrors.LoanContractNotFound.Code,registerPaymentResult.Error.Code);
        Assert.Equal(NotFoundErrors.LoanContractNotFound.Type,registerPaymentResult.Error.Type);
        Assert.Empty(context.Contracts.Items);
        Assert.Equal(0, context.UnitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task RegisterPaymentAsync_ShouldReturnDomainError_WhenPaymentAmountInvalid()
    {
        //arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.PaymentRecordedAt);
        
       
        const string idempotencyToken = "abc";
        
        const decimal paymentAmount = -1000;
        
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();
        
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
        
        var registerPaymentCommand = new RegisterPaymentCommand(
            LoanContractId: loanContract!.Id,
            EffectiveDate:TestDates.PaymentEffectiveDate,
            Amount:paymentAmount,
            idempotencyToken);
        await context.Contracts.AddAsync(loanContract);
        //act
        var registerPaymentResult = await context.Sut.RegisterPaymentAsync(registerPaymentCommand);
        //assert
        Assert.True(registerPaymentResult.IsFailed);
        Assert.Equal(PaymentErrors.PaymentAmountIsNegative.Code,registerPaymentResult.Error.Code);
        Assert.Equal(PaymentErrors.PaymentAmountIsNegative.Type,registerPaymentResult.Error.Type);
        Assert.Empty(loanContract.Payments);
        Assert.Equal(0, context.UnitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task WhenPaymentAlreadyExistsWithSamePayload_ReturnsExistingPaymentWithoutSaving()
    {
        // Arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.PaymentRecordedAt);

        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .Build();

        await context.Applications.AddAsync(application);
        await context.Contracts.AddAsync(contract);

        var command = new RegisterPaymentCommand(
            LoanContractId: contract.Id,
            EffectiveDate: TestDates.PaymentEffectiveDate,
            Amount: 1_000m,
            IdempotencyKey: "payment-request-123");

        // Act
        var firstResult =
            await context.Sut.RegisterPaymentAsync(command);

        var secondResult =
            await context.Sut.RegisterPaymentAsync(command);

        // Assert
        Assert.True(firstResult.IsSuccess, firstResult.Message);
        Assert.True(secondResult.IsSuccess, secondResult.Message);

        var payment = Assert.Single(contract.Payments);

        Assert.Equal(
            firstResult.Value,
            secondResult.Value);

        Assert.Equal(
            payment.Id,
            secondResult.Value);

        Assert.Equal(
            "payment-request-123",
            payment.IdempotencyKey);

        Assert.Equal(
            1,
            context.UnitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task RegisterPaymentAsync_WhenExistingPaymentHasSamePayload_ReturnsExistingPaymentId()
    {
        // Arrange
        const string idempotencyKey = "payment-request-123";
        const decimal amount = 10_000m;
        var context = new LoanContractHandlerTestContext(
            TestTime.PaymentRecordedAt);
    
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .WithPayment(TestDates.PaymentEffectiveDate, amount, TestTime.PaymentRecordedAt, idempotencyKey)
            .Build();

        await context.Applications.AddAsync(application);
        await context.Contracts.AddAsync(contract);

        var command = new RegisterPaymentCommand(
            LoanContractId: contract.Id,
            EffectiveDate: TestDates.PaymentEffectiveDate,
            Amount: amount,
            IdempotencyKey: idempotencyKey);

        // Act
        var result =
            await context.Sut.RegisterPaymentAsync(command);
        
        // Assert
        Assert.True(result.IsSuccess, result.Message);
        var payment = Assert.Single(contract.Payments);

        Assert.Equal(
            "payment-request-123",
            payment.IdempotencyKey);

        Assert.Equal(
            0,
            context.UnitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task RegisterPaymentAsync_WhenExistingPaymentHasDifferentPayload_ReturnsIdempotencyPayloadConflict()
    {
        // Arrange
        const string idempotencyKey = "payment-request-123";
        const decimal amount = 10_000m;
        var context = new LoanContractHandlerTestContext(
            TestTime.PaymentRecordedAt);
    
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .WithPayment(TestDates.PaymentEffectiveDate, amount, TestTime.PaymentRecordedAt, idempotencyKey)
            .Build();

        await context.Applications.AddAsync(application);
        await context.Contracts.AddAsync(contract);

        var command = new RegisterPaymentCommand(
            LoanContractId: contract.Id,
            EffectiveDate: TestDates.PaymentEffectiveDate,
            Amount: amount + 100,
            IdempotencyKey: idempotencyKey);

        // Act
        var result =
            await context.Sut.RegisterPaymentAsync(command);
        
        // Assert
        Assert.True(result.IsFailed);
        Assert.Single(contract.Payments);

        Assert.Equal(PaymentErrors.PaymentIdempotencyPayloadConflict.Code,result.Error.Code);
        Assert.Equal(PaymentErrors.PaymentIdempotencyPayloadConflict.Type,result.Error.Type);

        Assert.Equal(
            0,
            context.UnitOfWork.SaveChangesCallCount);
    }
    
    
    [Fact]
    public async Task RegisterPaymentAsync_WhenConcurrencyConflictOccursAndSamePaymentExists_ReturnsExistingPaymentId()
    {
        // Arrange
        const string idempotencyKey =
            "payment-request-123";

        const decimal amount = 1_000m;

        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .WithPayment(
                TestDates.PaymentEffectiveDate,
                amount,
                TestTime.PaymentRecordedAt,
                idempotencyKey)
            .Build();

        var concurrentPayment =
            Assert.Single(contract.Payments);

        var store = new FakeLoanStore();

        var applicationRepository =
            new FakeLoanApplicationRepository(store);

        var contractRepository =
            new FakeLoanContractRepository(store);

        await applicationRepository.AddAsync(application);
        await contractRepository.AddAsync(contract);

        var paymentQueryRepository =
            new ScriptedPaymentQueryRepository(
                null,
                concurrentPayment);

        var unitOfWork = new FakeUnitOfWork
        {
            SaveResult = Result.Failed(
                LoanErrors.LoanContractConcurrencyConflict)
        };

        var clock =
            new FakeClock(TestTime.PaymentRecordedAt);

        var handler = new LoanContractHandler(
            contractRepository,
            applicationRepository,
            unitOfWork,
            clock,
            paymentQueryRepository,
            UnitOfWorkLogger);

        var command = new RegisterPaymentCommand(
            LoanContractId: contract.Id,
            EffectiveDate: concurrentPayment.EffectiveDate,
            Amount: concurrentPayment.Amount,
            IdempotencyKey: concurrentPayment.IdempotencyKey);

        // Act
        var result =
            await handler.RegisterPaymentAsync(command);

        // Assert
        Assert.True(
            result.IsSuccess,
            result.Error?.Message);

        Assert.Equal(
            concurrentPayment.Id,
            result.Value);

        Assert.Equal(
            1,
            unitOfWork.SaveChangesCallCount);

        Assert.Equal(
            2,
            paymentQueryRepository.CallCount);
        
    }
    
    [Fact]
    public async Task RegisterPaymentAsync_WhenPaymentIdempotencyConflictOccursAndSamePaymentExists_ReturnsExistingPaymentId()
    {
        // Arrange
        const string idempotencyKey =
            "payment-request-123";

        const decimal amount = 1_000m;

        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .WithPayment(
                TestDates.PaymentEffectiveDate,
                amount,
                TestTime.PaymentRecordedAt,
                idempotencyKey)
            .Build();

        var concurrentPayment =
            Assert.Single(contract.Payments);

        var store = new FakeLoanStore();

        var applicationRepository =
            new FakeLoanApplicationRepository(store);

        var contractRepository =
            new FakeLoanContractRepository(store);

        await applicationRepository.AddAsync(application);
        await contractRepository.AddAsync(contract);

        var paymentQueryRepository =
            new ScriptedPaymentQueryRepository(
                null,
                concurrentPayment);

        var unitOfWork = new FakeUnitOfWork
        {
            SaveResult = Result.Failed(
                PaymentErrors.IdempotencyKeyAlreadyExists)
        };

        var clock =
            new FakeClock(TestTime.PaymentRecordedAt);

        var handler = new LoanContractHandler(
            contractRepository,
            applicationRepository,
            unitOfWork,
            clock,
            paymentQueryRepository,
            UnitOfWorkLogger);

        var command = new RegisterPaymentCommand(
            LoanContractId: contract.Id,
            EffectiveDate: concurrentPayment.EffectiveDate,
            Amount: concurrentPayment.Amount,
            IdempotencyKey: concurrentPayment.IdempotencyKey);

        // Act
        var result =
            await handler.RegisterPaymentAsync(command);

        // Assert
        Assert.True(
            result.IsSuccess,
            result.Error?.Message);

        Assert.Equal(
            concurrentPayment.Id,
            result.Value);

        Assert.Equal(
            1,
            unitOfWork.SaveChangesCallCount);

        Assert.Equal(
            2,
            paymentQueryRepository.CallCount);
    }
    
   [Fact]
    public async Task RegisterPaymentAsync_WhenConcurrencyConflictOccursAndPaymentDoesNotExist_ReturnsConcurrencyConflict()
    {
        // Arrange
        const string idempotencyKey =
            "payment-request-123";

        const decimal amount = 1_000m;

        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .Build();

        var store = new FakeLoanStore();

        var applicationRepository =
            new FakeLoanApplicationRepository(store);

        var contractRepository =
            new FakeLoanContractRepository(store);

        await applicationRepository.AddAsync(application);
        await contractRepository.AddAsync(contract);

        var paymentQueryRepository =
            new ScriptedPaymentQueryRepository(
                null,
                null);

        var unitOfWork = new FakeUnitOfWork
        {
            SaveResult = Result.Failed(
                LoanErrors.LoanContractConcurrencyConflict)
        };

        var clock =
            new FakeClock(TestTime.PaymentRecordedAt);

        var handler = new LoanContractHandler(
            contractRepository,
            applicationRepository,
            unitOfWork,
            clock,
            paymentQueryRepository,
            UnitOfWorkLogger);

        var command = new RegisterPaymentCommand(
            LoanContractId: contract.Id,
            EffectiveDate: TestDates.PaymentEffectiveDate,
            Amount: amount,
            IdempotencyKey: idempotencyKey);

        // Act
        var result =
            await handler.RegisterPaymentAsync(command);

        // Assert
        Assert.True(
            result.IsFailed,
            result.Error?.Message);

        Assert.NotNull(result.Error);

        Assert.Equal(
            LoanErrors.LoanContractConcurrencyConflict.Code,
            result.Error.Code);

        Assert.Equal(
            LoanErrors.LoanContractConcurrencyConflict.Type,
            result.Error.Type);

        Assert.Equal(
            1,
            unitOfWork.SaveChangesCallCount);

        Assert.Equal(
            2,
            paymentQueryRepository.CallCount);
    }
    
    [Fact]
    public async Task RegisterPaymentAsync_WhenRecoveryFindsConcurrentPayment_ReturnsPersistedPaymentIdInsteadOfLocalPaymentId()
    {
        // Arrange
        const string idempotencyKey = "payment-request-123";
        const decimal amount = 1_000m;

        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();

        /*
         * Этот платёж играет роль записи,
         * уже сохранённой конкурентным запросом.
         */
        var contract = LoanContractBuilder
            .Active(application)
            .WithPayment(
                TestDates.PaymentEffectiveDate,
                amount,
                TestTime.PaymentRecordedAt,
                idempotencyKey)
            .Build();

        var persistedPayment = Assert.Single(contract.Payments);

        var store = new FakeLoanStore();

        var applicationRepository =
            new FakeLoanApplicationRepository(store);

        var contractRepository =
            new FakeLoanContractRepository(store);

        await applicationRepository.AddAsync(application);
        await contractRepository.AddAsync(contract);

        /*
         * Первое чтение: платежа ещё нет.
         * Второе чтение (recovery): платёж уже появился в БД.
         */
        var paymentQueryRepository =
            new ScriptedPaymentQueryRepository(
                null,
                persistedPayment);

        var unitOfWork = new FakeUnitOfWork
        {
            SaveResult = Result.Failed(
                PaymentErrors.IdempotencyKeyAlreadyExists)
        };

        var clock = new FakeClock(TestTime.PaymentRecordedAt);

        var handler = new LoanContractHandler(
            contractRepository,
            applicationRepository,
            unitOfWork,
            clock,
            paymentQueryRepository,
            UnitOfWorkLogger);

        var command = new RegisterPaymentCommand(
            LoanContractId: contract.Id,
            EffectiveDate: TestDates.PaymentEffectiveDate,
            Amount: amount,
            IdempotencyKey: idempotencyKey);

        // Act
        var result = await handler.RegisterPaymentAsync(command);

        // Assert
        Assert.True(result.IsSuccess, result.Error?.Message);

        /*
         * Локальный платёж создан текущим запросом
         * и не был сохранён из-за неудачного SaveChanges.
         */
        var localPayment = contract.Payments
            .Single(payment => payment.Id != persistedPayment.Id);

        Assert.NotEqual(persistedPayment.Id, localPayment.Id);

        Assert.Equal(persistedPayment.Id, result.Value);
        Assert.NotEqual(localPayment.Id, result.Value);

        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
        Assert.Equal(2, paymentQueryRepository.CallCount);
    }
    
   [Fact]
    public async Task RegisterPaymentAsync_WhenRecoveryFindsPaymentWithDifferentPayload_ReturnsIdempotencyPayloadConflict()
    {
        // Arrange
        const string idempotencyKey =
            "payment-request-123";

        const decimal commandAmount = 1_000m;
        const decimal concurrentPaymentAmount = 1_100m;

        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();

        /*
         * Этот платёж играет роль платежа,
         * сохранённого конкурентным запросом.
         *
         * Idempotency key совпадает с командой,
         * но сумма отличается.
         */
        var contract = LoanContractBuilder
            .Active(application)
            .WithPayment(
                TestDates.PaymentEffectiveDate,
                concurrentPaymentAmount,
                TestTime.PaymentRecordedAt,
                idempotencyKey)
            .Build();

        var concurrentPayment =
            Assert.Single(contract.Payments);

        var store = new FakeLoanStore();

        var applicationRepository =
            new FakeLoanApplicationRepository(store);

        var contractRepository =
            new FakeLoanContractRepository(store);

        await applicationRepository.AddAsync(application);
        await contractRepository.AddAsync(contract);

        /*
         * Первый поиск: платежа ещё нет.
         * Recovery-поиск: конкурентный платёж появился.
         */
        var paymentQueryRepository =
            new ScriptedPaymentQueryRepository(
                null,
                concurrentPayment);

        var unitOfWork = new FakeUnitOfWork
        {
            SaveResult = Result.Failed(
                LoanErrors.LoanContractConcurrencyConflict)
        };

        var clock =
            new FakeClock(TestTime.PaymentRecordedAt);

        var handler = new LoanContractHandler(
            contractRepository,
            applicationRepository,
            unitOfWork,
            clock,
            paymentQueryRepository,
            UnitOfWorkLogger);

        var command = new RegisterPaymentCommand(
            LoanContractId: contract.Id,
            EffectiveDate: TestDates.PaymentEffectiveDate,
            Amount: commandAmount,
            IdempotencyKey: idempotencyKey);

        /*
         * Предусловия теста:
         * ключ и дата совпадают, отличается только сумма.
         */
        Assert.Equal(
            command.IdempotencyKey,
            concurrentPayment.IdempotencyKey);

        Assert.Equal(
            command.EffectiveDate,
            concurrentPayment.EffectiveDate);

        Assert.NotEqual(
            command.Amount,
            concurrentPayment.Amount);

        // Act
        var result =
            await handler.RegisterPaymentAsync(command);

        // Assert
        Assert.True(
            result.IsFailed,
            "Recovery с отличающимся payload должен завершиться ошибкой.");

        Assert.NotNull(result.Error);

        Assert.Equal(
            PaymentErrors.PaymentIdempotencyPayloadConflict.Code,
            result.Error.Code);

        Assert.Equal(
            PaymentErrors.PaymentIdempotencyPayloadConflict.Type,
            result.Error.Type);

        Assert.Equal(
            1,
            unitOfWork.SaveChangesCallCount);

        Assert.Equal(
            2,
            paymentQueryRepository.CallCount);
    }
    
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task RegisterPaymentAsync_WhenIdempotencyKeyIsMissing_ReturnsValidationError(
        string? idempotencyKey)
    {
        // Arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.PaymentRecordedAt);

        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .Build();

        await context.Contracts.AddAsync(contract);

        var command = new RegisterPaymentCommand(
            LoanContractId: contract.Id,
            EffectiveDate: TestDates.PaymentEffectiveDate,
            Amount: 1_000m,
            IdempotencyKey: idempotencyKey!);

        // Act
        var result =
            await context.Sut.RegisterPaymentAsync(command);

        // Assert
        Assert.True(result.IsFailed);
        Assert.NotNull(result.Error);

        Assert.Equal(
            PaymentErrors.IdempotencyKeyEmpty.Code,
            result.Error.Code);

        Assert.Equal(
            PaymentErrors.IdempotencyKeyEmpty.Type,
            result.Error.Type);

        Assert.Empty(contract.Payments);

        Assert.Equal(
            0,
            context.UnitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task RegisterPaymentAsync_WhenIdempotencyKeyExceedsMaximumLength_ReturnsValidationError()
    {
        // Arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.PaymentRecordedAt);

        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .Build();

        await context.Contracts.AddAsync(contract);

        var tooLongIdempotencyKey = new string(
            'a',
            PaymentLimits.IdempotencyKeyMaxLength + 1);

        var command = new RegisterPaymentCommand(
            LoanContractId: contract.Id,
            EffectiveDate: TestDates.PaymentEffectiveDate,
            Amount: 1_000m,
            IdempotencyKey: tooLongIdempotencyKey);

        // Act
        var result =
            await context.Sut.RegisterPaymentAsync(command);

        // Assert
        Assert.True(result.IsFailed);
        Assert.NotNull(result.Error);

        Assert.Equal(
            PaymentErrors.IdempotencyKeyTooLong.Code,
            result.Error.Code);

        Assert.Equal(
            PaymentErrors.IdempotencyKeyTooLong.Type,
            result.Error.Type);

        Assert.Empty(contract.Payments);

        Assert.Equal(
            0,
            context.UnitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task RegisterPaymentAsync_WhenIdempotencyKeyHasMaximumLength_RegistersPayment()
    {
        // Arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.PaymentRecordedAt);

        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .Build();

        await context.Contracts.AddAsync(contract);

        var maximumLengthIdempotencyKey = new string(
            'a',
            PaymentLimits.IdempotencyKeyMaxLength);

        var command = new RegisterPaymentCommand(
            LoanContractId: contract.Id,
            EffectiveDate: TestDates.PaymentEffectiveDate,
            Amount: 1_000m,
            IdempotencyKey: maximumLengthIdempotencyKey);

        // Act
        var result =
            await context.Sut.RegisterPaymentAsync(command);

        // Assert
        Assert.True(
            result.IsSuccess,
            result.Error?.Message);

        var payment =
            Assert.Single(contract.Payments);

        Assert.Equal(
            maximumLengthIdempotencyKey,
            payment.IdempotencyKey);

        Assert.Equal(
            PaymentLimits.IdempotencyKeyMaxLength,
            payment.IdempotencyKey.Length);

        Assert.Equal(
            result.Value,
            payment.Id);

        Assert.Equal(
            1,
            context.UnitOfWork.SaveChangesCallCount);
    }

    #endregion

    #region GetDebdt
     [Fact]
    public async Task GetDebtAsync_ShouldReturnDebt()
    {
        //arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.LoanContractCreated);
        
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();
        
        var loanContract  = LoanContractBuilder
            .Active(application)
            .Build();
        
        var firstScheduleItem = loanContract!.ScheduleItems.First();
        await context.Contracts.AddAsync(loanContract!);
        var getDebtQuery = new GetDebtQuery(
            LoanContractId: loanContract!.Id,
            OnDate:firstScheduleItem.DueDate);
        //act
        var debtResult = await context.Sut.GetDebtAsync(getDebtQuery);
        Assert.True(debtResult.IsSuccess);
        var debt = debtResult.Value;
        //assert
        Assert.True(debtResult.IsSuccess);
        Assert.Equal(firstScheduleItem.AmountDue,debt);
        Assert.Equal(0, context.UnitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task GetDebtAsync_ShouldFail_WhenContractNotFound()
    {
        //arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.LoanContractCreated);
        
       
        var getDebtQuery = new GetDebtQuery(
            LoanContractId: Guid.NewGuid(),
            OnDate:TestDates.ContractStartDate);
        //act
        var debtResult = await context.Sut.GetDebtAsync(getDebtQuery);
        //assert
        Assert.True(debtResult.IsFailed);
        Assert.Equal(NotFoundErrors.LoanContractNotFound.Code,debtResult.Error.Code);
        Assert.Equal(NotFoundErrors.LoanContractNotFound.Type,debtResult.Error.Type);
        Assert.Equal(0, context.UnitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task GetDebtAsync_ShouldReturnDomainError_WhenDateIsDefault()
    {
        // Arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.LoanContractCreated);
        
        
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();
        
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
        
        await context.Contracts.AddAsync(loanContract);

        var query = new GetDebtQuery(
            LoanContractId: loanContract.Id,
            OnDate: default);
        
        // Act
        var result = await context.Sut.GetDebtAsync(query);
        
        // Assert
        Assert.True(result.IsFailed);
        Assert.Equal(PaymentErrors.PaymentEffectiveDateEmpty.Code, result.Error.Code);
        Assert.Equal(PaymentErrors.PaymentEffectiveDateEmpty.Type, result.Error.Type);
        Assert.Equal(0, context.UnitOfWork.SaveChangesCallCount);
    }
    

    #endregion

    #region CloseContract
    [Fact]
    public async Task CloseAsync_ShouldCloseFullyPaidContract()
    {
        //arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.ClosedAt);
       
        
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();
        
        var loanContract = LoanContractBuilder
            .FullyPaid(application)
            .Build();
        
        var closeContractCommand = new CloseLoanContractCommand(
            LoanContractId: loanContract!.Id);
        await context.Contracts.AddAsync(loanContract);
        //act
        var closeContractResult = await context.Sut.CloseContractAsync(closeContractCommand);
        var storedContract  = context.Contracts.Items.Single();
        //assert
        Assert.True(closeContractResult.IsSuccess);
        Assert.Equal(TestTime.ClosedAt, storedContract.CloseDate);
        Assert.Equal(LoanContractStatus.Closed, storedContract.Status);
        Assert.Equal(1, context.UnitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task CloseAsync_ShouldReturnDomainError_WhenContractHasRemainingAmount()
    {
        //arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.ClosedAt);
        
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();
        
        var loanContract = LoanContractBuilder
            .Active(application)
            .WithPayment(TestDates.PaymentEffectiveDate, 10_000m, TestTime.PaymentRecordedAt)
            .Build();
        var closeContractCommand = new CloseLoanContractCommand(
            LoanContractId: loanContract!.Id);
        await context.Contracts.AddAsync(loanContract);
        var storedContract  = context.Contracts.Items.Single();
        //act
        var closeContractResult = await context.Sut.CloseContractAsync(closeContractCommand);
        //assert
        Assert.True(closeContractResult.IsFailed);
        Assert.Equal(PaymentErrors.ExistNotPaidOffPayment.Code, closeContractResult.Error.Code);
        Assert.Equal(PaymentErrors.ExistNotPaidOffPayment.Type, closeContractResult.Error.Type);
        Assert.Equal(LoanContractStatus.Active, storedContract.Status);
        Assert.Null(storedContract.CloseDate);
        Assert.Equal(0, context.UnitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task CloseAsync_ShouldFail_WhenContractNotFound()
    {
        // Arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.ClosedAt);
        
        var command = new CloseLoanContractCommand(
            LoanContractId: Guid.NewGuid());
        
        // Act
        var result = await context.Sut.CloseContractAsync(command);
        // Assert
        Assert.True(result.IsFailed);
        Assert.Equal(NotFoundErrors.LoanContractNotFound.Code, result.Error.Code);
        Assert.Equal(NotFoundErrors.LoanContractNotFound.Type, result.Error.Type);
        Assert.Equal(0, context.UnitOfWork.SaveChangesCallCount);
    }

    #endregion

    #region Get

    [Fact]
    public async Task GetLoanContractByIdAsync_ShouldReturnContract_WhenExists()
    {
        //arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.LoanContractCreated);
        
        
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();
        
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
        
        Assert.NotNull(loanContract);
        await context.Contracts.AddAsync(loanContract!);
        var getLoanContractQuery = new GetLoanContractByIdQuery(loanContract.Id);
        //act
        var getLoanContractResult = await context.Sut.GetLoanContractByIdAsync(getLoanContractQuery);
        Assert.True(getLoanContractResult.IsSuccess);
        var loanContractDto = getLoanContractResult.Value;
        //assert
        Assert.NotNull(loanContractDto);
        Assert.Equal(loanContract.Id, loanContractDto.Id);
        Assert.Equal(loanContract.StartDate, loanContractDto.StartDate);
        Assert.Equal(loanContract.TermMonths, loanContractDto.TermMonths);
        Assert.Equal(LoanContractStatusDto.Active, loanContractDto.Status);
        Assert.Equal(loanContract.Amount, loanContractDto.Amount);
    }
    
    [Fact]
    public async Task GetLoanContractByIdAsync_ShouldReturnNotFound_WhenDoesNotExist()
    {
        //arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.LoanContractCreated);
        
        var getLoanContractQuery = new GetLoanContractByIdQuery(Guid.NewGuid());
        //act
        var getLoanContractResult = await context.Sut.GetLoanContractByIdAsync(getLoanContractQuery);
        //assert
        Assert.True(getLoanContractResult.IsFailed);
        Assert.Equal(NotFoundErrors.LoanContractNotFound.Code,getLoanContractResult.Error.Code );
        Assert.Equal(NotFoundErrors.LoanContractNotFound.Type,getLoanContractResult.Error.Type );
  
    }
    
    [Fact]
    public async Task GetLoanContractsAsync_ShouldReturnPagedList()
    {
        //arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.LoanContractCreated);
        const int pageNumber = 1;
        const int pageSize = 10;
        
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();
        
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
        
        Assert.NotNull(loanContract);
        await context.Contracts.AddAsync(loanContract!);
        var getLoanContractQuery = new GetAllLoanContractsQuery(pageNumber, pageSize);
        //act
        var getLoanContractResult = await context.Sut.GetLoanContractsAsync(getLoanContractQuery);
        Assert.True(getLoanContractResult.IsSuccess);
        var loanContractsPaged = getLoanContractResult.Value;
        Assert.NotNull(loanContractsPaged);
        Assert.NotEmpty(loanContractsPaged.Items);
        var loanContractDto = loanContractsPaged.Items.Single();
        //assert
        Assert.NotNull(loanContractDto);
        Assert.Equal(loanContract.Id, loanContractDto.Id);
        Assert.Equal(loanContract.StartDate, loanContractDto.StartDate);
        Assert.Equal(loanContract.TermMonths, loanContractDto.TermMonths);
        Assert.Equal(LoanContractStatusDto.Active, loanContractDto.Status);
        Assert.Equal(loanContract.Amount, loanContractDto.Amount);
        Assert.Equal(pageNumber, loanContractsPaged.PageNumber);
        Assert.Equal(pageSize, loanContractsPaged.PageSize);
        Assert.Equal(1, loanContractsPaged.TotalCount);
    }
    
    [Fact]
    public async Task GetLoanContractsAsync_ShouldFail_WhenPageNumberInvalid()
    {
        //arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.LoanContractCreated);
        const int pageNumber = -1;
        const int pageSize = 10;
        
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();
        
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
        
        Assert.NotNull(loanContract);
        await context.Contracts.AddAsync(loanContract!);
        var getLoanContractsQuery = new GetAllLoanContractsQuery(pageNumber, pageSize);
        //act
        var getLoanContractsResult = await context.Sut.GetLoanContractsAsync(getLoanContractsQuery);
        Assert.True(getLoanContractsResult.IsFailed);
        
        //assert
        Assert.Equal(
            PagedResultErrors.InvalidPageNumber.Code,
            getLoanContractsResult.Error.Code );
        Assert.Equal(
            PagedResultErrors.InvalidPageNumber.Type,
            getLoanContractsResult.Error.Type);
        
    }
    
    [Fact]
    public async Task GetLoanContractsAsync_ShouldFail_WhenPageSizeInvalid()
    {
        //arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.LoanContractCreated);
        const int pageNumber = 1;
        const int pageSize = 0;
        
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();
        
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
        
        Assert.NotNull(loanContract);
        await context.Contracts.AddAsync(loanContract!);
        var getLoanContractsQuery = new GetAllLoanContractsQuery(pageNumber, pageSize);
        //act
        var getLoanContractsResult = await context.Sut.GetLoanContractsAsync(getLoanContractsQuery);
        Assert.True(getLoanContractsResult.IsFailed);
        
        //assert

        Assert.Equal(PagedResultErrors.InvalidPageSize.Code,getLoanContractsResult.Error.Code );
        Assert.Equal(PagedResultErrors.InvalidPageSize.Type,getLoanContractsResult.Error.Type );
        
    }

    [Fact]
    public async Task GetContracts_ShouldReturnSecondPage_WhenMultipleItemsExist()
    {
        // arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.LoanContractCreated);
        
        var startDate = TestDates.ContractStartDate;
        
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();
        
        var first = LoanContractBuilder
            .Active(application)
            .WithStartDate(TestDates.ContractStartDate)
            .Build();
            
           
        var second = LoanContractBuilder
            .Active(application)
            .WithStartDate(startDate.AddDays(2))
            .Build();
        
        
        var third = LoanContractBuilder
            .Active(application)
            .WithStartDate(startDate.AddDays(3))
            .Build();
        
        var fourth = LoanContractBuilder
            .Active(application)
            .WithStartDate(startDate.AddDays(4))
            .Build();
        
        var fifth = LoanContractBuilder
            .Active(application)
            .WithStartDate(startDate.AddDays(5))
            .Build();

        await context.Contracts.AddAsync(third);
        await context.Contracts.AddAsync(first);
        await context.Contracts.AddAsync(fifth);
        await context.Contracts.AddAsync(second);
        await context.Contracts.AddAsync(fourth);

        var secondPageQuery = new GetAllLoanContractsQuery(
            PageNumber: 2,
            PageSize: 2);

        var thirdPageQuery = new GetAllLoanContractsQuery(
            PageNumber: 3,
            PageSize: 2);

        // act
        var secondPageResult = await context.Sut.GetLoanContractsAsync(secondPageQuery);
        var thirdPageResult = await context.Sut.GetLoanContractsAsync(thirdPageQuery);

        // assert
        Assert.True(secondPageResult.IsSuccess);
        Assert.True(thirdPageResult.IsSuccess);

        var secondPage = secondPageResult.Value!;
        var thirdPage = thirdPageResult.Value!;

        Assert.Equal(5, secondPage.TotalCount);
        Assert.Equal(2, secondPage.PageNumber);
        Assert.Equal(2, secondPage.PageSize);
        Assert.Equal(2, secondPage.Items.Count);

        Assert.Equal(
            new[] { third.Id, second.Id },
            secondPage.Items.Select(x => x.Id).ToArray());

        Assert.Equal(5, thirdPage.TotalCount);
        Assert.Equal(3, thirdPage.PageNumber);
        Assert.Equal(2, thirdPage.PageSize);
        Assert.Single(thirdPage.Items);

        Assert.Equal(
            new[] { first.Id },
            thirdPage.Items.Select(x => x.Id).ToArray());
    }
    
    [Fact]
    public async Task GetLoanContractsAsync_ShouldFail_WhenPageNumberExceedsMaximum()
    {
        // Arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.LoanContractCreated);

        const int pageNumber = 10_001;  // > PaginationLimits.MaxPageNumber
        const int pageSize = 10;

        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();

        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();

        Assert.NotNull(loanContract);
        await context.Contracts.AddAsync(loanContract!);

        var query = new GetAllLoanContractsQuery(pageNumber, pageSize);

        // Act
        var result = await context.Sut.GetLoanContractsAsync(query);

        // Assert
        Assert.True(result.IsFailed);
        Assert.Equal(
            PagedResultErrors.InvalidPageNumber.Code,
            result.Error!.Code);
        Assert.Equal(
            PagedResultErrors.InvalidPageNumber.Type,
            result.Error.Type);
    }

    [Fact]
    public async Task GetLoanContractsAsync_ShouldFail_WhenPageSizeExceedsMaximum()
    {
        // Arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.LoanContractCreated);

        const int pageNumber = 1;
        const int pageSize = 101;  // > PaginationLimits.MaxPageSize

        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();

        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();

        Assert.NotNull(loanContract);
        await context.Contracts.AddAsync(loanContract!);

        var query = new GetAllLoanContractsQuery(pageNumber, pageSize);

        // Act
        var result = await context.Sut.GetLoanContractsAsync(query);

        // Assert
        Assert.True(result.IsFailed);
        Assert.Equal(
            PagedResultErrors.InvalidPageSize.Code,
            result.Error!.Code);
        Assert.Equal(
            PagedResultErrors.InvalidPageSize.Type,
            result.Error.Type);
    }

    [Fact]
    public async Task GetLoanContractsAsync_ShouldSucceed_WhenPageNumberIsAtMaximum()
    {
        // Arrange
        var context = new LoanContractHandlerTestContext(
            TestTime.LoanContractCreated);

        const int pageNumber = 10_000;  // == PaginationLimits.MaxPageNumber
        const int pageSize = 100;       // == PaginationLimits.MaxPageSize

        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();

        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();

        Assert.NotNull(loanContract);
        await context.Contracts.AddAsync(loanContract!);

        var query = new GetAllLoanContractsQuery(pageNumber, pageSize);

        // Act
        var result = await context.Sut.GetLoanContractsAsync(query);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!.Items);  // Нет данных на странице 10000
    }


    #endregion
}