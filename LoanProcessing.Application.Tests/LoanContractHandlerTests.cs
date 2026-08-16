using LoanProcessing.Application.Common;
using LoanProcessing.Application.LoanContracts;
using LoanProcessing.Application.LoanContracts.enums;
using LoanProcessing.Application.LoanContracts.Queries;
using LoanProcessing.Application.Tests.Fake;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;
using LoanProcessing.Testing.Builders;
using LoanProcessing.Testing.Common;

namespace LoanProcessing.Application.Tests;

public class LoanContractHandlerTests
{
    #region CreateContract
     [Fact]
    public async Task CreateFromApplicationAsync_ShouldCreateContract_WhenApplicationApproved()
    {
        //arrange
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new FakeClock(TestTime.LoanContractCreated);
        var loanContractService = new LoanContractHandler(loanContractRepository,
            loanApplicationRepository,
            unitOfWork,
            clock);

        var loanApplication =  LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();

        await loanApplicationRepository.AddAsync(loanApplication);
        var createContractCommand = new CreateLoanContractCommand(
            LoanApplicationId: loanApplication.Id,
            StartDate: TestDates.ContractStartDate);
        //act
        var createContractResult = await loanContractService.CreateFromApplicationAsync(createContractCommand);
        Assert.True(createContractResult.IsSuccess);
        var storedContract  = loanContractRepository.Items.Single();
        //assert
        Assert.NotEqual(Guid.Empty,createContractResult.Value );
        Assert.Contains(loanContractRepository.Items, x => x.Id == createContractResult.Value);
        Assert.Equal(TestDates.ContractStartDate, storedContract.StartDate);
        Assert.Equal(loanApplication.BorrowerId, storedContract.BorrowerId);
        Assert.Equal(loanApplication.RequestedAmount, storedContract.Amount);
        Assert.Equal(loanApplication.TermMonths, storedContract.TermMonths);
        Assert.Equal(LoanContractStatus.Active, storedContract.Status);
        Assert.Equal(storedContract.TermMonths,storedContract.ScheduleItems.Count);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task CreateFromApplicationAsync_ShouldCreateContract_AndMarkApplicationAsContractCreated()
{
    // Arrange
    var loanApplicationRepository = new FakeLoanApplicationRepository();
    var loanContractRepository = new FakeLoanContractRepository();
    var unitOfWork = new FakeUnitOfWork();
    var clock = new FakeClock(TestTime.LoanContractCreated);

    var service = new LoanContractHandler(
        loanContractRepository,
        loanApplicationRepository,
        unitOfWork,
        clock );

    var application = LoanApplicationBuilder.Approved()
        .WithCreatedAt(TestTime.CreatedAt)
        .WithSubmittedAt(TestTime.SubmittedAt)
        .WithApprovedAt(TestTime.ApprovedAt)
        .Build();

    await loanApplicationRepository.AddAsync(application);
    
    var command = new CreateLoanContractCommand(
        application.Id,
        TestDates.ContractStartDate);

    // Act
    var result = await service.CreateFromApplicationAsync(command);

    // Assert
    Assert.True(result.IsSuccess, result.Message);

    var updatedApplication = await loanApplicationRepository.GetByIdAsync(application.Id);

    Assert.NotNull(updatedApplication);
    Assert.Equal(LoanApplicationStatus.ContractCreated, updatedApplication.Status);
    
    var createdContract = Assert.Single(loanContractRepository.Items);
    Assert.Equal(application.Id, createdContract.LoanApplicationId);
    Assert.Equal(application.BorrowerId, createdContract.BorrowerId);
    Assert.Equal(application.RequestedAmount, createdContract.Amount);
    Assert.Equal(application.TermMonths, createdContract.TermMonths);

    Assert.Equal(1, unitOfWork.SaveChangesCallCount);
}
    
    [Fact]
    public async Task CreateFromApplicationAsync_ShouldReturnConflict_WhenSaveChangesReturnsDuplicateContractError()
    {
        // arrange
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork
        {
            SaveResult = Result.Failed(LoanErrors.LoanContractAlreadyExists)
        };
        var clock = new FakeClock(TestTime.LoanContractCreated);

        var handler = new LoanContractHandler(
            loanContractRepository,
            loanApplicationRepository,
            unitOfWork,
            clock);
        
        var application = LoanApplicationBuilder.Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();
        
        await loanApplicationRepository.AddAsync(application);
       
        var command = new CreateLoanContractCommand(
            LoanApplicationId: application.Id,
            StartDate: TestDates.ContractStartDate);

        // act
        var result = await handler.CreateFromApplicationAsync(command);

        // assert
        Assert.True(result.IsFailed);

        Assert.Equal(
            LoanErrors.LoanContractAlreadyExists.Code,
            result.Error!.Code);

        Assert.Equal(
            LoanErrors.LoanContractAlreadyExists.Type,
            result.Error.Type);

        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task CreateFromApplicationAsync_ShouldFail_WhenContractAlreadyExistsForApplication()
    {
        // Arrange
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new FakeClock(TestTime.LoanContractCreated);
        var service = new LoanContractHandler(
            loanContractRepository,
            loanApplicationRepository,
            unitOfWork,
            clock);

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

        await loanApplicationRepository.AddAsync(application);
        await loanContractRepository.AddAsync(existingContract);

        var command = new CreateLoanContractCommand(
            application.Id,
            TestDates.ContractStartDate);

        // Act
        var result = await service.CreateFromApplicationAsync(command);

        // Assert
        Assert.True(result.IsFailed);
        Assert.Equal(LoanErrors.LoanContractAlreadyExists.Code, result.Error!.Code);

        Assert.Single(loanContractRepository.Items);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task CreateFromApplicationAsync_ShouldFail_WhenApplicationNotFound()
    {
        //arrange
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new FakeClock(TestTime.LoanContractCreated);
        var loanContractService = new LoanContractHandler(
            loanContractRepository,
            loanApplicationRepository,
            unitOfWork,
            clock);
        var createContractCommand = new CreateLoanContractCommand(
            LoanApplicationId: Guid.NewGuid(),
            StartDate: TestDates.ContractStartDate);
        //act
        var createContractResult = await loanContractService.CreateFromApplicationAsync(createContractCommand);
        //assert
        Assert.True(createContractResult.IsFailed);
        Assert.Empty(loanContractRepository.Items);
        Assert.Equal(NotFoundErrors.LoanApplicationNotFound.Code, createContractResult.Error.Code);
        Assert.Equal(NotFoundErrors.LoanApplicationNotFound.Type, createContractResult.Error.Type);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task CreateFromApplicationAsync_ShouldReturnDomainError_WhenApplicationNotApproved()
    {
        //arrange
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new FakeClock(TestTime.LoanContractCreated);
        var loanContractService = new LoanContractHandler(
            loanContractRepository,
            loanApplicationRepository,
            unitOfWork,
            clock);
        var loanApplication =  LoanApplicationBuilder
            .Submitted()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .Build();
       
        await loanApplicationRepository.AddAsync(loanApplication);
        var createContractCommand = new CreateLoanContractCommand(
            LoanApplicationId: loanApplication.Id,
            StartDate: TestDates.ContractStartDate);
        //act
        var createContractResult = await loanContractService.CreateFromApplicationAsync(createContractCommand);

        //assert
        Assert.True(createContractResult.IsFailed);
        Assert.Empty(loanContractRepository.Items);
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid.Code,createContractResult.Error.Code);
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid.Type,createContractResult.Error.Type);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    #endregion

    #region RegisterPayment
    [Fact]
    public async Task RegisterPaymentAsync_WhenPaymentIsValid_AddsPaymentAndSaves()
    {
        var contracts = new FakeLoanContractRepository();
        var applications = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new FakeClock(TestTime.PaymentRecordedAt);

        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .Build();

        await contracts.AddAsync(contract);

        var handler = new LoanContractHandler(
            contracts,
            applications,
            unitOfWork,
            clock);

        var command = new RegisterPaymentCommand(
            contract.Id,
            TestDates.PaymentEffectiveDate,
            1_000m);

        var result =
            await handler.RegisterPaymentAsync(command);

        Assert.True(result.IsSuccess, result.Message);

        var payment = Assert.Single(contract.Payments);
        Assert.Equal(1_000m, payment.Amount);
        Assert.Equal(clock.UtcNow, payment.RecordedAt);

        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task  RegisterPayment_WithFullyPaid_AddsPayment()
    {
        // Arrange
        
        var contracts = new FakeLoanContractRepository();
        var applications = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new FakeClock(TestTime.PaymentRecordedAt);

        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .Build();

        await contracts.AddAsync(contract);

        var handler = new LoanContractHandler(
            contracts,
            applications,
            unitOfWork,
            clock);

        var command = new RegisterPaymentCommand(
            contract.Id,
            TestDates.PaymentEffectiveDate,
            12_000m);

        var result =
            await handler.RegisterPaymentAsync(command);

        Assert.True(result.IsSuccess, result.Message);

        var payment = Assert.Single(contract.Payments);
        Assert.Equal(12_000m, payment.Amount);
        Assert.Equal(clock.UtcNow, payment.RecordedAt);

        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
        Assert.Equal(0, contract.RemainingAmount);
    }
    
    [Fact]
    public async Task RegisterPaymentAsync_ShouldFail_WhenContractNotFound()
    {
        //arrange
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new FakeClock(TestTime.PaymentRecordedAt);
        var loanContractService = new LoanContractHandler(
            loanContractRepository,
            loanApplicationRepository,
            unitOfWork,
            clock);
        var registerPaymentCommand = new RegisterPaymentCommand(
            LoanContractId: Guid.NewGuid(),
            EffectiveDate:TestDates.PaymentEffectiveDate,
            Amount:1000);
        //act
        var registerPaymentResult = await loanContractService.RegisterPaymentAsync(registerPaymentCommand);
        //assert
        Assert.True(registerPaymentResult.IsFailed);
        Assert.Equal(NotFoundErrors.LoanContractNotFound.Code,registerPaymentResult.Error.Code);
        Assert.Equal(NotFoundErrors.LoanContractNotFound.Type,registerPaymentResult.Error.Type);
        Assert.Empty(loanContractRepository.Items);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task RegisterPaymentAsync_ShouldReturnDomainError_WhenPaymentAmountInvalid()
    {
        //arrange
        
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new FakeClock(TestTime.PaymentRecordedAt);
        var loanContractService = new LoanContractHandler(
            loanContractRepository,
            loanApplicationRepository,
            unitOfWork,
            clock);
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
            Amount:paymentAmount);
        await loanContractRepository.AddAsync(loanContract);
        //act
        var registerPaymentResult = await loanContractService.RegisterPaymentAsync(registerPaymentCommand);
        //assert
        Assert.True(registerPaymentResult.IsFailed);
        Assert.Equal(PaymentErrors.PaymentAmountIsNegative.Code,registerPaymentResult.Error.Code);
        Assert.Equal(PaymentErrors.PaymentAmountIsNegative.Type,registerPaymentResult.Error.Type);
        Assert.Empty(loanContract.Payments);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }
    

    #endregion

    #region GetDebdt
     [Fact]
    public async Task GetDebtAsync_ShouldReturnDebt()
    {
        //arrange
        
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new FakeClock(TestTime.LoanContractCreated);
        var loanContractService = new LoanContractHandler(
            loanContractRepository,
            loanApplicationRepository,
            unitOfWork,
            clock);
        
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();
        
        var loanContract  = LoanContractBuilder
            .Active(application)
            .Build();
        
        var firstScheduleItem = loanContract!.ScheduleItems.First();
        await loanContractRepository.AddAsync(loanContract!);
        var getDebtQuery = new GetDebtQuery(
            LoanContractId: loanContract!.Id,
            OnDate:firstScheduleItem.DueDate);
        //act
        var debtResult = await loanContractService.GetDebtAsync(getDebtQuery);
        Assert.True(debtResult.IsSuccess);
        var debt = debtResult.Value;
        //assert
        Assert.True(debtResult.IsSuccess);
        Assert.Equal(firstScheduleItem.AmountDue,debt);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task GetDebtAsync_ShouldFail_WhenContractNotFound()
    {
        //arrange
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new FakeClock(TestTime.LoanContractCreated);
        var loanContractService = new LoanContractHandler(
            loanContractRepository,
            loanApplicationRepository,
            unitOfWork,
            clock);
        var getDebtQuery = new GetDebtQuery(
            LoanContractId: Guid.NewGuid(),
            OnDate:TestDates.ContractStartDate);
        //act
        var debtResult = await loanContractService.GetDebtAsync(getDebtQuery);
        //assert
        Assert.True(debtResult.IsFailed);
        Assert.Equal(NotFoundErrors.LoanContractNotFound.Code,debtResult.Error.Code);
        Assert.Equal(NotFoundErrors.LoanContractNotFound.Type,debtResult.Error.Type);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task GetDebtAsync_ShouldReturnDomainError_WhenDateIsDefault()
    {
        var contractRepository = new FakeLoanContractRepository();
        var applicationRepository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new FakeClock(TestTime.LoanContractCreated);
        var service = new LoanContractHandler(
            contractRepository,
            applicationRepository,
            unitOfWork,
            clock);
        
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();
        
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
        
        await contractRepository.AddAsync(loanContract);

        var query = new GetDebtQuery(
            LoanContractId: loanContract.Id,
            OnDate: default);

        var result = await service.GetDebtAsync(query);

        Assert.True(result.IsFailed);
        Assert.Equal(PaymentErrors.PaymentEffectiveDateEmpty.Code, result.Error.Code);
        Assert.Equal(PaymentErrors.PaymentEffectiveDateEmpty.Type, result.Error.Type);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }
    

    #endregion

    #region CloseContract
    [Fact]
    public async Task CloseAsync_ShouldCloseFullyPaidContract()
    {
        //arrange
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new FakeClock(TestTime.ClosedAt);
        var loanContractService = new LoanContractHandler(
            loanContractRepository,
            loanApplicationRepository,
            unitOfWork,
            clock);
        
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();
        
        var loanContract = LoanContractBuilder
            .FullyPaid(application)
            .Build();
        
        var closeContractCommand = new CloseLoanContractCommand(
            LoanContractId: loanContract!.Id);
        await loanContractRepository.AddAsync(loanContract);
        //act
        var closeContractResult = await loanContractService.CloseContractAsync(closeContractCommand);
        var storedContract  = loanContractRepository.Items.Single();
        //assert
        Assert.True(closeContractResult.IsSuccess);
        Assert.Equal(TestTime.ClosedAt, storedContract.CloseDate);
        Assert.Equal(LoanContractStatus.Closed, storedContract.Status);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task CloseAsync_ShouldReturnDomainError_WhenContractHasRemainingAmount()
    {
        //arrange
        
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
      
        var clock = new FakeClock(TestTime.ClosedAt);
        var loanContractService = new LoanContractHandler(
            loanContractRepository,
            loanApplicationRepository,
            unitOfWork,
            clock);
       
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
        await loanContractRepository.AddAsync(loanContract);
        var storedContract  = loanContractRepository.Items.Single();
        //act
        var closeContractResult = await loanContractService.CloseContractAsync(closeContractCommand);
        //assert
        Assert.True(closeContractResult.IsFailed);
        Assert.Equal(PaymentErrors.ExistNotPaidOffPayment.Code, closeContractResult.Error.Code);
        Assert.Equal(PaymentErrors.ExistNotPaidOffPayment.Type, closeContractResult.Error.Type);
        Assert.Equal(LoanContractStatus.Active, storedContract.Status);
        Assert.Null(storedContract.CloseDate);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task CloseAsync_ShouldFail_WhenContractNotFound()
    {
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new FakeClock(TestTime.ClosedAt);
        var service = new LoanContractHandler(
            loanContractRepository,
            loanApplicationRepository,
            unitOfWork,
            clock);

        var command = new CloseLoanContractCommand(
            LoanContractId: Guid.NewGuid());

        var result = await service.CloseContractAsync(command);

        Assert.True(result.IsFailed);
        Assert.Equal(NotFoundErrors.LoanContractNotFound.Code, result.Error.Code);
        Assert.Equal(NotFoundErrors.LoanContractNotFound.Type, result.Error.Type);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    #endregion

    #region Get

    [Fact]
    public async Task GetLoanContractByIdAsync_ShouldReturnContract_WhenExists()
    {
        //arrange
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new FakeClock(TestTime.LoanContractCreated);
        var loanContractService = new LoanContractHandler(
            loanContractRepository,
            loanApplicationRepository,
            unitOfWork,
            clock);
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();
        
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
        
        Assert.NotNull(loanContract);
        await loanContractRepository.AddAsync(loanContract!);
        var getLoanContractQuery = new GetLoanContractByIdQuery(loanContract.Id);
        //act
        var getLoanContractResult = await loanContractService.GetLoanContractByIdAsync(getLoanContractQuery);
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
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new FakeClock(TestTime.LoanContractCreated);
        var loanContractService = new LoanContractHandler(
            loanContractRepository,
            loanApplicationRepository,
            unitOfWork,
            clock);
        
        var getLoanContractQuery = new GetLoanContractByIdQuery(Guid.NewGuid());
        //act
        var getLoanContractResult = await loanContractService.GetLoanContractByIdAsync(getLoanContractQuery);
        //assert
        Assert.True(getLoanContractResult.IsFailed);
        Assert.Equal(NotFoundErrors.LoanContractNotFound.Code,getLoanContractResult.Error.Code );
        Assert.Equal(NotFoundErrors.LoanContractNotFound.Type,getLoanContractResult.Error.Type );
  
    }
    
    [Fact]
    public async Task GetLoanContractsAsync_ShouldReturnPagedList()
    {
        //arrange
        const int pageNumber = 1;
        const int pageSize = 10;
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new FakeClock(TestTime.LoanContractCreated);
        var loanContractService = new LoanContractHandler(
            loanContractRepository,
            loanApplicationRepository,
            unitOfWork,
            clock);
        
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();
        
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
        
        Assert.NotNull(loanContract);
        await loanContractRepository.AddAsync(loanContract!);
        var getLoanContractQuery = new GetAllLoanContractsQuery(pageNumber, pageSize);
        //act
        var getLoanContractResult = await loanContractService.GetLoanContractsAsync(getLoanContractQuery);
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
        const int pageNumber = -1;
        const int pageSize = 10;
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new FakeClock(TestTime.LoanContractCreated);
        var loanContractService = new LoanContractHandler(
            loanContractRepository,
            loanApplicationRepository,
            unitOfWork,
            clock);
        
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();
        
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
        
        Assert.NotNull(loanContract);
        await loanContractRepository.AddAsync(loanContract!);
        var getLoanContractsQuery = new GetAllLoanContractsQuery(pageNumber, pageSize);
        //act
        var getLoanContractsResult = await loanContractService.GetLoanContractsAsync(getLoanContractsQuery);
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
        const int pageNumber = 1;
        const int pageSize = 0;
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new FakeClock(TestTime.LoanContractCreated);
        var loanContractService = new LoanContractHandler(
            loanContractRepository,
            loanApplicationRepository,
            unitOfWork,
            clock);
        
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(100_000m)
            .Build();
        
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
        
        Assert.NotNull(loanContract);
        await loanContractRepository.AddAsync(loanContract!);
        var getLoanContractsQuery = new GetAllLoanContractsQuery(pageNumber, pageSize);
        //act
        var getLoanContractsResult = await loanContractService.GetLoanContractsAsync(getLoanContractsQuery);
        Assert.True(getLoanContractsResult.IsFailed);
        
        //assert

        Assert.Equal(PagedResultErrors.InvalidPageSize.Code,getLoanContractsResult.Error.Code );
        Assert.Equal(PagedResultErrors.InvalidPageSize.Type,getLoanContractsResult.Error.Type );
        
    }

    [Fact]
    public async Task GetContracts_ShouldReturnSecondPage_WhenMultipleItemsExist()
    {
        // arrange
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new FakeClock(TestTime.LoanContractCreated);
        var service = new LoanContractHandler(
            loanContractRepository,
            loanApplicationRepository,
            unitOfWork,
            clock);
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

        await loanContractRepository.AddAsync(third);
        await loanContractRepository.AddAsync(first);
        await loanContractRepository.AddAsync(fifth);
        await loanContractRepository.AddAsync(second);
        await loanContractRepository.AddAsync(fourth);

        var secondPageQuery = new GetAllLoanContractsQuery(
            PageNumber: 2,
            PageSize: 2);

        var thirdPageQuery = new GetAllLoanContractsQuery(
            PageNumber: 3,
            PageSize: 2);

        // act
        var secondPageResult = await service.GetLoanContractsAsync(secondPageQuery);
        var thirdPageResult = await service.GetLoanContractsAsync(thirdPageQuery);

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

    #endregion
}