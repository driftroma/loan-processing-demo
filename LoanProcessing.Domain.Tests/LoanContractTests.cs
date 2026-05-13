using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Domain.Tests;


public class LoanContractTests
{
    static readonly DateTime StartDateContract = new DateTime(2020, 02, 10);
    static readonly DateTime ApproveDateLoanApplication = new DateTime(2020, 02, 5);
    const int TermMonth = 60;
    const decimal RequestAmount = 100_000m;
    
    #region CreateContract
     [Fact]
    public void CreateFromApprovedApplication_Should_CreateActiveContract()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        
        Assert.NotNull(loanContract);
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_ShouldFail_WhenLoanApplicationIsDraft()
    {
        var loanApplication = GenerateDraftLoanApplication();
        var exception = Assert.Throws<ArgumentException>(() => LoanProcessing.Domain.Contracts.LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract));
        
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid, exception.Message);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_ShouldFail_WhenApplicationIsSubmitted()
    {
        var loanApplication = GenerateSubmittedLoanApplication();
        var exception = Assert.Throws<ArgumentException>(() => LoanProcessing.Domain.Contracts.LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract));
        
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid, exception.Message);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_ShouldFail_WhenApplicationIsRejected()
    {
        var loanApplication = GenerateRejectedLoanApplication();
        var exception = Assert.Throws<ArgumentException>(() => LoanProcessing.Domain.Contracts.LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract));
        
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid, exception.Message);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_ShouldFail_WhenStartDateIsDefault()
    {
        DateTime startDate = default;
        var loanApplication = GenerateApprovedLoanApplication();
        var exception = Assert.Throws<ArgumentException>(() => LoanProcessing.Domain.Contracts.LoanContract.CreateFromApprovedApplication(loanApplication,startDate));
        
        Assert.Equal(LoanErrors.StartDateEmpty, exception.Message);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_ShouldFail_WhenStartDateBeforeApprovedAt()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var exception = Assert.Throws<ArgumentException>(() => LoanProcessing.Domain.Contracts.LoanContract.CreateFromApprovedApplication(loanApplication,ApproveDateLoanApplication.AddDays(-1)));
        
        Assert.Equal(LoanErrors.StartDateInvalid, exception.Message);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_Should_CreateScheduleWithTermMonthsCount()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        
        Assert.NotNull(loanContract);
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        Assert.NotEmpty(loanContract.ScheduleItems);
        Assert.Equal(TermMonth, loanContract.ScheduleItems.Count);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_Should_Create_InstallmentNumbersFromOneToTermMonths()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        Assert.NotNull(loanContract);
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        
        Assert.Equal(TermMonth, loanContract.ScheduleItems.Count);
        int[] installmentNumbers = loanContract.ScheduleItems.Select(x => x.InstallmentNumber).ToArray();
        for (int i = 1; i < TermMonth; i++)
        {
            // Сравниваем текущий элемент с предыдущим
            Assert.True(installmentNumbers[i] - installmentNumbers[i - 1] == 1, 
                $"Ошибка на индексе {i}: элемент {installmentNumbers[i]} не больше предыдущего {installmentNumbers[i - 1]} на 1.");
        }
    }
    
    [Fact]
    public void CreateFromApprovedApplication_Should_CreateDueDatesMonthlyAfterStartDate()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        Assert.NotNull(loanContract);
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        
        Assert.Equal(TermMonth, loanContract.ScheduleItems.Count);
        DateTime[] dueDates = loanContract.ScheduleItems.Select(x => x.DueDate).ToArray();
        for (int i = 1; i < TermMonth; i++)
        {
            // Сравниваем текущий элемент с предыдущим
            Assert.True(dueDates[i - 1].AddMonths(1) == dueDates[i],
            $"Ошибка на индексе {i}: Даты платежей должный отличаться ровно на 1 месяц. {dueDates[i]} , {dueDates[i - 1]} " );
        }
    }
    
    [Fact]
    public void CreateFromApprovedApplication_Should_CreateScheduleWithTotalAmountEqualToContractAmount()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        
        Assert.NotNull(loanContract);
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        Assert.Equal(loanContract.Amount, loanContract.TotalScheduledAmount);

    }
    
    [Fact]
    public void CreateFromApprovedApplication_Should_SetAllRequiredFieleds()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        Assert.NotNull(loanContract);
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        Assert.Equal(loanApplication.Id, loanContract.LoanApplicationId);
        Assert.Equal(loanApplication.BorrowerId, loanContract.BorrowerId);
        Assert.Equal(loanApplication.RequestedAmount, loanContract.Amount);
        Assert.Equal(loanApplication.TermMonths, loanContract.TermMonths);
        Assert.Equal(StartDateContract, loanContract.StartDate);
        var firstScheduleItem = loanContract.ScheduleItems.Where(x => x.InstallmentNumber == 1).Select(z => z.DueDate).First();
        var lastScheduleItem = loanContract.ScheduleItems.Where(x => x.InstallmentNumber == loanContract.ScheduleItems.Count - 1 ).Select(z => z.DueDate).First();

        Assert.Equal(StartDateContract, loanContract.StartDate);
        Assert.Equal(StartDateContract.AddMonths(1), firstScheduleItem);
        Assert.Equal(StartDateContract.AddMonths(TermMonth - 1), lastScheduleItem);
        Assert.Equal(loanContract.Amount, loanContract.TotalScheduledAmount);
    }
    


    #endregion
   
    #region RegisterPayment
    [Fact]
    public void RegisterPayment_Should_AddPayment()
    {
        var amount = 1000;
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        loanContract.RegisterPayment(StartDateContract.AddDays(1), amount);
        
        Assert.NotNull(loanContract);
        Assert.NotEmpty(loanContract.Payments);
        var payment = loanContract.Payments.Single();
        Assert.NotNull(payment);
        Assert.Equal(StartDateContract.AddDays(1),payment.PaidAt);
        Assert.Equal(amount,payment.Amount);
        Assert.Equal(loanContract.Id,payment.LoanContractId);
    }
    
    
    [Fact]
    public void RegisterPayment_ShouldFail_WhenContractIsClosed()
    {
        var amount = 100000;
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        loanContract.RegisterPayment(StartDateContract.AddDays(1), amount);
        loanContract.CloseLoanContract(StartDateContract.AddDays(1));
        var resultPayment = loanContract.RegisterPayment(StartDateContract.AddDays(1), amount);
        
        Assert.True(resultPayment.IsFailed);
        Assert.Equal(LoanErrors.LoanContractIsClosed,resultPayment.Message);
    }
    
    [Fact]
    public void RegisterPayment_ShouldFail_WhenPaymentDateIsDefault()
    {
        var amount = 100000;
        DateTime paymentDate = default;
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        var resultPayment = loanContract.RegisterPayment(paymentDate, amount);
   
        Assert.True(resultPayment.IsFailed);
        Assert.Equal(PaymentErrors.PaymentDateEmpty,resultPayment.Message);
    }
    
    [Fact]
    public void RegisterPayment_ShouldFail_WhenPaymentDateBeforeStartDate()
    {
        var amount = 100000;
        DateTime paymentDate = StartDateContract.AddDays(-1);
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        var resultPayment = loanContract.RegisterPayment(paymentDate, amount);
   
        Assert.True(resultPayment.IsFailed);
        Assert.Equal(PaymentErrors.PaymentDateEarlierStartDateOfContract,resultPayment.Message);
    }
    
    [Fact]
    public void RegisterPayment_ShouldFail_WhenAmountIsZero()
    {
        var amount = 0;
        DateTime paymentDate = StartDateContract.AddDays(1);
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        var resultPayment = loanContract.RegisterPayment(paymentDate, amount);
   
        Assert.True(resultPayment.IsFailed);
        Assert.Equal(PaymentErrors.PaymentAmountIsNegative,resultPayment.Message);
    }
    
    [Fact]
    public void RegisterPayment_ShouldFail_WhenAmountIsNegative()
    {
        var amount = -100;
        DateTime paymentDate = StartDateContract.AddDays(1);
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        var resultPayment = loanContract.RegisterPayment(paymentDate, amount);
   
        Assert.True(resultPayment.IsFailed);
        Assert.Equal(PaymentErrors.PaymentAmountIsNegative,resultPayment.Message);
    }
    
    [Fact]
    public void RegisterPayment_ShouldFail_WhenAmountGreaterThanRemainingAmount()
    {
        var amount = 200000;
        DateTime paymentDate = StartDateContract.AddDays(1);
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        var resultPayment = loanContract.RegisterPayment(paymentDate, amount);
   
        Assert.True(resultPayment.IsFailed);
        Assert.Equal(PaymentErrors.PaymentAmountIsAboveThenLoanAmount,resultPayment.Message);
    }
    
    [Fact]
    public void RegisterPayment_ShouldDecreaseRemainingAmount()
    {
        var amount = 10000;
        var remainingAmount  = RequestAmount - 10000;
        DateTime paymentDate = StartDateContract.AddDays(1);
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        var resultPayment = loanContract.RegisterPayment(paymentDate, amount);
   
        Assert.True(resultPayment.IsSuccess);
        Assert.Equal(remainingAmount,loanContract.RemainingAmount);
    }

    #endregion

    #region DebtOn
    [Fact]
    public void DebtOn_ShouldBeZero_BeforeFirstDueDate()
    {
        DateTime debtDate = StartDateContract.AddDays(-1);
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        var debtOn = loanContract.DebtOn(debtDate);
        
        Assert.Equal(0,debtOn);
    }
    
    [Fact]
    public void DebtOn_ShouldEqualDueAmount_WhenNoPaymentsAndFirstPaymentIsDue()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        var scheduleItem = loanContract.ScheduleItems.Single(x => x.InstallmentNumber == 1);
        var debtOn = loanContract.DebtOn(scheduleItem.DueDate);
        
        Assert.Equal(scheduleItem.AmountDue,debtOn);
    }
    
    [Fact]
    public void DebtOn_ShouldDecrease_WhenPaymentRegisteredBeforeDate()
    {
        var amount = 1000;
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        var scheduleItem = loanContract.ScheduleItems.Single(x => x.InstallmentNumber == 1);
        loanContract.RegisterPayment(scheduleItem.DueDate.AddDays(-10), amount);
        var debtOn = loanContract.DebtOn(scheduleItem.DueDate);
        
        Assert.Equal(scheduleItem.AmountDue - amount,debtOn);
    }
    
    [Fact]
    public void DebtOn_ShouldIgnorePaymentsAfterGivenDate()
    {
        var amount = 1000;
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        var scheduleItem = loanContract.ScheduleItems.Single(x => x.InstallmentNumber == 1);
        loanContract.RegisterPayment(scheduleItem.DueDate.AddDays(10), amount);
        var debtOn = loanContract.DebtOn(scheduleItem.DueDate);
        
        Assert.Equal(scheduleItem.AmountDue,debtOn);
    }
    
    [Fact]
    public void DebtOn_ShouldIgnoreScheduleItemsAfterGivenDate()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        var scheduleItemFirst = loanContract.ScheduleItems.Single(x => x.InstallmentNumber == 1);
        var scheduleItemSecond = loanContract.ScheduleItems.Single(x => x.InstallmentNumber == 2);
        
        var debtOn = loanContract.DebtOn(scheduleItemFirst.DueDate);
        
        Assert.Equal(scheduleItemFirst.AmountDue,debtOn);
        Assert.NotEqual(scheduleItemFirst.AmountDue + scheduleItemSecond.AmountDue,debtOn);
    }
    
    [Fact]
    public void DebtOn_ShouldNotReturnNegativeDebt_WhenOverpaidIfYouAllowOverpayment()
    {
        var amount = 2000;
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        var scheduleItem = loanContract.ScheduleItems.Single(x => x.InstallmentNumber == 1);
        var scheduleItemNext = loanContract.ScheduleItems.Single(x => x.InstallmentNumber == 2);
        loanContract.RegisterPayment(scheduleItem.DueDate, amount);
        var debtOn = loanContract.DebtOn(scheduleItem.DueDate);
        var debtOnNext = loanContract.DebtOn(scheduleItemNext.DueDate);
        
        
        Assert.Equal(0,debtOn);
        Assert.Equal(scheduleItemNext.AmountDue - (amount - scheduleItem.AmountDue ),debtOnNext);
    }
    
    
    
    [Fact]
    public void DebtOn_ShouldIncludeAllDueScheduleItems_WhenNoPaymentsWereMade()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        var scheduleItemFirst = loanContract.ScheduleItems.Single(x => x.InstallmentNumber == 1);
        var scheduleItemSecond = loanContract.ScheduleItems.Single(x => x.InstallmentNumber == 2);
        var debtOn = loanContract.DebtOn(scheduleItemSecond.DueDate);
        
        Assert.Empty(loanContract.Payments);
        Assert.Equal(scheduleItemFirst.AmountDue + scheduleItemSecond.AmountDue,debtOn);
    }
    
    #endregion

    #region CloseContract
    
    [Fact]
    public void CloseLoanContract_ShouldFail_WhenContractHasRemainingAmount()
    {
        var amount = 10000;
        DateTime paymentDate = StartDateContract.AddDays(1);
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        loanContract.RegisterPayment(paymentDate, amount);
        var resultCloseContract = loanContract.CloseLoanContract(paymentDate);
   
        Assert.True(resultCloseContract.IsFailed);
        Assert.Equal(PaymentErrors.ExistNotPaidOffPayment,resultCloseContract.Message);
        Assert.Equal(LoanContractStatus.Active,loanContract.Status);
        Assert.Null(loanContract.CloseDate);
    }
    
    [Fact]
    public void CloseLoanContract_ShouldClose_WhenFullyPaid()
    {
        var amount = 100000;
        DateTime paymentDate = StartDateContract.AddDays(1);
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        loanContract.RegisterPayment(paymentDate, amount);
        var resultCloseContract = loanContract.CloseLoanContract(paymentDate);
   
        Assert.True(resultCloseContract.IsSuccess);
        Assert.Equal(LoanContractStatus.Closed,loanContract.Status);
        Assert.Equal(paymentDate,loanContract.CloseDate);
    }
    
    [Fact]
    public void CloseLoanContract_ShouldFail_WhenAlreadyClosed()
    {
        var amount = 100000;
        DateTime paymentDate = StartDateContract.AddDays(1);
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        loanContract.RegisterPayment(paymentDate, amount);
        var againTryCloseContract = loanContract.CloseLoanContract(paymentDate.AddDays(1));
   
        Assert.True(againTryCloseContract.IsFailed);
        Assert.Equal(LoanErrors.LoanContractIsClosed ,againTryCloseContract.Message);
        Assert.Equal(LoanContractStatus.Closed,loanContract.Status);
        Assert.Equal(paymentDate,loanContract.CloseDate);
    }
    
    [Fact]
    public void CloseLoanContract_ShouldFail_WhenCloseDateBeforeStartDate()
    {
        var amount = 100000;
        DateTime paymentDate = StartDateContract.AddDays(1);
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        loanContract.RegisterPayment(paymentDate, amount);
        var resultCloseContract = loanContract.CloseLoanContract(StartDateContract.AddDays(-1));
   
        Assert.True(resultCloseContract.IsFailed);
        Assert.Equal(LoanErrors.LoanContractClosedDateEarlierStartDate  ,resultCloseContract.Message);
        Assert.Equal(LoanContractStatus.Active,loanContract.Status);
        Assert.Null(loanContract.CloseDate);

    }
    
    [Fact]
    public void CloseLoanContract_ShouldFail_WhenCloseDateIsDefault()
    {
        var amount = 100000;
        DateTime paymentDate = StartDateContract.AddDays(1);
        DateTime closedDate = default;
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        loanContract.RegisterPayment(paymentDate, amount);
        var resultCloseContract = loanContract.CloseLoanContract(closedDate);
   
        Assert.True(resultCloseContract.IsFailed);
        Assert.Equal(LoanErrors.LoanContractClosedDateIsEmpty  ,resultCloseContract.Message);
        Assert.Equal(LoanContractStatus.Active,loanContract.Status);
        Assert.Null(loanContract.CloseDate);

    }
    

    #endregion

    #region Private
    private LoanApplication GenerateSubmittedLoanApplication()
    {
        DateTime submittedDate = new  DateTime(2000, 2, 2);
        var loanApplication = GenerateDraftLoanApplication();
        loanApplication.Submit(submittedDate);
        
        return loanApplication;
    }

    private LoanApplication GenerateApprovedLoanApplication()
    {
        DateTime submittedDate = new  DateTime(2000, 2, 2);
        var loanApplication = GenerateDraftLoanApplication();
        loanApplication.Submit(submittedDate);
        loanApplication.Approve(ApproveDateLoanApplication);
        
        return loanApplication;
    }
    
    private LoanApplication GenerateRejectedLoanApplication()
    {
        DateTime submittedDate = new  DateTime(2000, 2, 2);
        DateTime rejectedDate = new  DateTime(2000, 2, 2);
        var loanApplication = GenerateDraftLoanApplication();
        loanApplication.Submit(submittedDate);
        loanApplication.Reject(rejectedDate,"test reason");
        
        return loanApplication;
    }
    
    private LoanApplication GenerateDraftLoanApplication()
    {
        Guid borrowerId = new Guid("26266E77-4955-4F8C-8CE5-E78CD06BEA62");
        
        DateTime createdDate = new  DateTime(2000, 2, 1);
        var loanApplication =   LoanApplication.Create(borrowerId,TermMonth,RequestAmount,createdDate);
        
        return loanApplication;
    }
    

    #endregion
    
}