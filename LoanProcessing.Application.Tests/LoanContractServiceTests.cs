using LoanProcessing.Application.Common;
using LoanProcessing.Application.Contracts;
using LoanProcessing.Application.Tests.Fake;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Application.Tests;

public class LoanContractServiceTests
{
    private static readonly DateTime CreateApplicationDate = new (2026, 1, 1);
    const string TestReason = "testReason";

    #region CreateContract
     [Fact]
    public async Task CreateFromApplicationAsync_ShouldCreateContract_WhenApplicationApproved()
    {
        //arrange
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var loanContractService = new LoanContractService(loanContractRepository, unitOfWork,loanApplicationRepository);

        var loanApplication = LoanApplication.Create(
            Guid.NewGuid(),
            12,
            100_000m,
            CreateApplicationDate);
        
        var submittedDate = CreateApplicationDate.AddDays(1);
        var approvedDate = CreateApplicationDate.AddDays(2);
        var startDate = CreateApplicationDate.AddDays(3);
        loanApplication.Submit(submittedDate);
        loanApplication.Approve(approvedDate);
        await loanApplicationRepository.AddAsync(loanApplication);
        var createContractCommand = new CreateLoanContractCommand(
            LoanApplicationId: loanApplication.Id,
            StartDate: startDate);
        //act
        var createContractResult = await loanContractService.CreateFromApplicationAsync(createContractCommand);
        var storedContract  = loanContractRepository.Items.Single();
        //assert
        Assert.True(createContractResult.IsSuccess);
        Assert.NotEqual(Guid.Empty,createContractResult.Value );
        Assert.Contains(loanContractRepository.Items, x => x.Id == createContractResult.Value);
        Assert.Equal(startDate, storedContract.StartDate);
        Assert.Equal(loanApplication.BorrowerId, storedContract.BorrowerId);
        Assert.Equal(loanApplication.RequestedAmount, storedContract.Amount);
        Assert.Equal(loanApplication.TermMonths, storedContract.TermMonths);
        Assert.Equal(LoanContractStatus.Active, storedContract.Status);
        Assert.Equal(storedContract.ScheduleItems.Count,storedContract.TermMonths );
        Assert.True(unitOfWork.SaveChangesCalled);
    }
    
    [Fact]
    public async Task CreateFromApplicationAsync_ShouldFail_WhenApplicationNotFound()
    {
        //arrange
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var loanContractService = new LoanContractService(loanContractRepository, unitOfWork,loanApplicationRepository);
        
  
        var createContractCommand = new CreateLoanContractCommand(
            LoanApplicationId: Guid.NewGuid(),
            StartDate: CreateApplicationDate);
        //act
        var createContractResult = await loanContractService.CreateFromApplicationAsync(createContractCommand);
        //assert
        Assert.True(createContractResult.IsFailed);
        Assert.Empty(loanContractRepository.Items);
        Assert.Equal(NotFoundErrors.LoanApplicationNotFound, createContractResult.Message);
        Assert.False(unitOfWork.SaveChangesCalled);
    }
    
    [Fact]
    public async Task CreateFromApplicationAsync_ShouldReturnDomainError_WhenApplicationNotApproved()
    {
        //arrange
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var loanContractService = new LoanContractService(loanContractRepository, unitOfWork,loanApplicationRepository);

        var loanApplication = LoanApplication.Create(
            Guid.NewGuid(),
            12,
            100_000m,
            CreateApplicationDate);
        
        var submittedDate = CreateApplicationDate.AddDays(1);
        var startDate = CreateApplicationDate.AddDays(3);
        loanApplication.Submit(submittedDate);
        await loanApplicationRepository.AddAsync(loanApplication);
        var createContractCommand = new CreateLoanContractCommand(
            LoanApplicationId: loanApplication.Id,
            StartDate: startDate);
        //act
        var createContractResult = await loanContractService.CreateFromApplicationAsync(createContractCommand);

        //assert
        Assert.True(createContractResult.IsFailed);
        Assert.Empty(loanContractRepository.Items);
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid,createContractResult.Message);
        Assert.False(unitOfWork.SaveChangesCalled);
    }

    #endregion

    #region RegisterPayment
     [Fact]
    public async Task RegisterPaymentAsync_ShouldRegisterPayment()
    {
        //arrange
        
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var loanContractService = new LoanContractService(loanContractRepository, unitOfWork,loanApplicationRepository);
        const decimal amount = 50_000m;
        var loanApplication = LoanApplication.Create(
            Guid.NewGuid(),
            12,
            100_000m,
            CreateApplicationDate);
        var submittedDate = CreateApplicationDate.AddDays(1);
        var approvedDate = CreateApplicationDate.AddDays(2);
        var startDate = CreateApplicationDate.AddDays(3);
        var paymentDate =  CreateApplicationDate.AddDays(4);
        loanApplication.Submit(submittedDate);
        loanApplication.Approve(approvedDate);
        await loanApplicationRepository.AddAsync(loanApplication);
        var loanContractResult =  LoanContract.CreateFromApprovedApplication(loanApplication, startDate);
        var loanContract = loanContractResult.Value;
        var registerPaymentCommand = new RegisterPaymentCommand(
            LoanContractId: loanContract!.Id,
            PaymentDate:paymentDate,
            Amount:amount);
        await loanContractRepository.AddAsync(loanContract);
        //act
        var registerPaymentResult = await loanContractService.RegisterPaymentAsync(registerPaymentCommand);
        var storedContract  = loanContractRepository.Items.Single();
        var payment = storedContract.Payments.Single(); 
        //assert
        Assert.True(registerPaymentResult.IsSuccess);
        Assert.NotEmpty(loanContractRepository.Items);
        Assert.NotNull(payment);
        Assert.Equal(paymentDate, payment.PaidAt);
        Assert.Equal(storedContract.Id, payment.LoanContractId);
        Assert.NotEmpty(storedContract.Payments);
        Assert.NotEqual(Guid.Empty,payment.Id);
        Assert.Single(storedContract.Payments);
        Assert.Equal(amount, payment.Amount);
        Assert.Equal(storedContract.Amount - payment.Amount,storedContract.RemainingAmount);
        Assert.NotEqual(Guid.Empty,payment.Id);
        Assert.True(unitOfWork.SaveChangesCalled);
    }
    
    [Fact]
    public async Task RegisterPaymentAsync_ShouldFail_WhenContractNotFound()
    {
        //arrange
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var loanContractService = new LoanContractService(loanContractRepository, unitOfWork,loanApplicationRepository);
        var registerPaymentCommand = new RegisterPaymentCommand(
            LoanContractId: Guid.NewGuid(),
            PaymentDate:CreateApplicationDate,
            Amount:1000);
        //act
        var registerPaymentResult = await loanContractService.RegisterPaymentAsync(registerPaymentCommand);
        //assert
        Assert.True(registerPaymentResult.IsFailed);
        Assert.Equal(NotFoundErrors.LoanContractNotFound,registerPaymentResult.Message);
        Assert.Empty(loanContractRepository.Items);
        Assert.False(unitOfWork.SaveChangesCalled);
    }
    
    [Fact]
    public async Task RegisterPaymentAsync_ShouldReturnDomainError_WhenPaymentAmountInvalid()
    {
        //arrange
        
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var loanContractService = new LoanContractService(loanContractRepository, unitOfWork,loanApplicationRepository);
        const decimal paymentAmount = -1000;
        var loanApplication = LoanApplication.Create(
            Guid.NewGuid(),
            12,
            100_000m,
            CreateApplicationDate);
        var submittedDate = CreateApplicationDate.AddDays(1);
        var approvedDate = CreateApplicationDate.AddDays(2);
        var startDate = CreateApplicationDate.AddDays(3);
        var paymentDate =  CreateApplicationDate.AddDays(4);
        loanApplication.Submit(submittedDate);
        loanApplication.Approve(approvedDate);
        await loanApplicationRepository.AddAsync(loanApplication);
        var loanContractResult =  LoanContract.CreateFromApprovedApplication(loanApplication, startDate);
        var loanContract = loanContractResult.Value;
        var registerPaymentCommand = new RegisterPaymentCommand(
            LoanContractId: loanContract!.Id,
            PaymentDate:paymentDate,
            Amount:paymentAmount);
        await loanContractRepository.AddAsync(loanContract);
        //act
        var registerPaymentResult = await loanContractService.RegisterPaymentAsync(registerPaymentCommand);
        //assert
        Assert.True(registerPaymentResult.IsFailed);
        Assert.Equal(PaymentErrors.PaymentAmountIsNegative,registerPaymentResult.Message);
        Assert.Empty(loanContract.Payments);
        Assert.False(unitOfWork.SaveChangesCalled);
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
        var loanContractService = new LoanContractService(loanContractRepository, unitOfWork,loanApplicationRepository);
        const decimal loanAmount = 100_000m;
        var loanApplication = LoanApplication.Create(
            Guid.NewGuid(),
            12,
            loanAmount,
            CreateApplicationDate);
        var submittedDate = CreateApplicationDate.AddDays(1);
        var approvedDate = CreateApplicationDate.AddDays(2);
        var startDate = CreateApplicationDate.AddDays(3);
        loanApplication.Submit(submittedDate);
        loanApplication.Approve(approvedDate);
        await loanApplicationRepository.AddAsync(loanApplication);
        var loanContractResult =  LoanContract.CreateFromApprovedApplication(loanApplication, startDate);
        var loanContract = loanContractResult.Value;
        var firstScheduleItem = loanContract!.ScheduleItems.First();
        await loanContractRepository.AddAsync(loanContract!);
        var getDebtQuery = new GetDebtQuery(
            LoanContractId: loanContract!.Id,
            OnDate:firstScheduleItem.DueDate);
        //act
        var debtResult = await loanContractService.GetDebtAsync(getDebtQuery);
        var debt = debtResult.Value;
        //assert
        Assert.True(debtResult.IsSuccess);
        Assert.Equal(debt,firstScheduleItem.AmountDue);
        Assert.False(unitOfWork.SaveChangesCalled);
    }
    
    [Fact]
    public async Task GetDebtAsync_ShouldFail_WhenContractNotFound()
    {
        //arrange
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var loanContractService = new LoanContractService(loanContractRepository, unitOfWork,loanApplicationRepository);
        var getDebtQuery = new GetDebtQuery(
            LoanContractId: Guid.NewGuid(),
            OnDate:CreateApplicationDate);
        //act
        var debtResult = await loanContractService.GetDebtAsync(getDebtQuery);
        //assert
        Assert.True(debtResult.IsFailed);
        Assert.Equal(NotFoundErrors.LoanContractNotFound,debtResult.Message);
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
        var loanContractService = new LoanContractService(loanContractRepository, unitOfWork,loanApplicationRepository);
        const decimal paymentAmount = 100_000m;
        var loanApplication = LoanApplication.Create(
            Guid.NewGuid(),
            12,
            100_000m,
            CreateApplicationDate);
        var submittedDate = CreateApplicationDate.AddDays(1);
        var approvedDate = CreateApplicationDate.AddDays(2);
        var startDate = CreateApplicationDate.AddDays(3);
        var paymentDate =  CreateApplicationDate.AddDays(4);
        loanApplication.Submit(submittedDate);
        loanApplication.Approve(approvedDate);
        await loanApplicationRepository.AddAsync(loanApplication);
        var loanContractResult =  LoanContract.CreateFromApprovedApplication(loanApplication, startDate);
        var loanContract = loanContractResult.Value;
        loanContract!.RegisterPayment(paymentDate,paymentAmount);
        var closeContractCommand = new CloseContractCommand(
            LoanContractId: loanContract!.Id,CloseDate:paymentDate
            );
        await loanContractRepository.AddAsync(loanContract);
        //act
        var closeContractResult = await loanContractService.CloseContractAsync(closeContractCommand);
        var storedContract  = loanContractRepository.Items.Single();
        //assert
        Assert.True(closeContractResult.IsSuccess);
        Assert.Equal(paymentDate, storedContract.CloseDate);
        Assert.Equal(LoanContractStatus.Closed, storedContract.Status);
        Assert.True(unitOfWork.SaveChangesCalled);
    }
    
    [Fact]
    public async Task CloseAsync_ShouldReturnDomainError_WhenContractHasRemainingAmount()
    {
        //arrange
        
        var loanApplicationRepository = new FakeLoanApplicationRepository();
        var loanContractRepository = new FakeLoanContractRepository();
        var unitOfWork = new FakeUnitOfWork();
        var loanContractService = new LoanContractService(loanContractRepository, unitOfWork,loanApplicationRepository);
        var loanApplication = LoanApplication.Create(
            Guid.NewGuid(),
            12,
            100_000m,
            CreateApplicationDate);
        var submittedDate = CreateApplicationDate.AddDays(1);
        var approvedDate = CreateApplicationDate.AddDays(2);
        var closeDate = CreateApplicationDate.AddDays(5);
        var startDate = CreateApplicationDate.AddDays(3);
      
        loanApplication.Submit(submittedDate);
        loanApplication.Approve(approvedDate);
        await loanApplicationRepository.AddAsync(loanApplication);
        var loanContractResult =  LoanContract.CreateFromApprovedApplication(loanApplication, startDate);
        var loanContract = loanContractResult.Value;
        var closeContractCommand = new CloseContractCommand(
            LoanContractId: loanContract!.Id,CloseDate:closeDate
        );
        await loanContractRepository.AddAsync(loanContract);
        var storedContract  = loanContractRepository.Items.Single();
        //act
        var closeContractResult = await loanContractService.CloseContractAsync(closeContractCommand);
        //assert
        Assert.True(closeContractResult.IsFailed);
        Assert.Equal(PaymentErrors.ExistNotPaidOffPayment, closeContractResult.Message);
        Assert.Equal(LoanContractStatus.Active, storedContract.Status);
        Assert.Null(storedContract.CloseDate);
        Assert.False(unitOfWork.SaveChangesCalled);
    }

    #endregion
   
    
   
}