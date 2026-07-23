using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Domain.Tests;


public class LoanContractTests
{
    static readonly DateOnly StartDateContract = TestUtils.UtcDateOnly(2020, 02, 10);
    static readonly DateTimeOffset ApproveDateLoanApplication = TestUtils.UtcDate(2020, 02, 5);
    const int TermMonth = 60;
    const decimal RequestAmount = 100_000m;
    
    #region CreateContract
     [Fact]
    public void CreateFromApprovedApplication_Should_CreateActiveContract()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var result = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        Assert.True(result.IsSuccess);
        var loanContract = result.Value!;

        Assert.NotNull(loanContract);
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_ShouldFail_WhenLoanApplicationIsDraft()
    {
        var loanApplication = GenerateDraftLoanApplication();
        var result = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        
        Assert.True(result.IsFailed);
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid.Code, result.Error.Code);
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid.Type, result.Error.Type);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_ShouldFail_WhenApplicationIsSubmitted()
    {
        var loanApplication = GenerateSubmittedLoanApplication();
        var result = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        Assert.True(result.IsFailed);
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid.Code, result.Error.Code);
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid.Type, result.Error.Type);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_ShouldFail_WhenApplicationIsRejected()
    {
        var loanApplication = GenerateRejectedLoanApplication();
        var result = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        
        Assert.True(result.IsFailed);
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid.Code, result.Error.Code);
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid.Type, result.Error.Type);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_ShouldFail_WhenStartDateIsDefault()
    {
        DateOnly startDate = default;
        var loanApplication = GenerateApprovedLoanApplication();
        var result =  LoanContract.CreateFromApprovedApplication(loanApplication,startDate);
        
        Assert.True(result.IsFailed);
        Assert.Equal(LoanErrors.StartDateEmpty.Code, result.Error.Code);
        Assert.Equal(LoanErrors.StartDateEmpty.Type, result.Error.Type);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_ShouldFail_WhenStartDateBeforeApprovedAt()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var startDate = DateOnly.FromDateTime(ApproveDateLoanApplication.AddDays(-1).UtcDateTime);
        var result = LoanContract.CreateFromApprovedApplication(loanApplication,startDate);
        
        Assert.True(result.IsFailed);
        Assert.Equal(LoanErrors.StartDateInvalid.Code, result.Error.Code);
        Assert.Equal(LoanErrors.StartDateInvalid.Type, result.Error.Type);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_Should_CreateScheduleWithTermMonthsCount()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var result = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        Assert.True(result.IsSuccess);

        var loanContract = result.Value!;
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        Assert.NotEmpty(loanContract.ScheduleItems);
        Assert.Equal(TermMonth, loanContract.ScheduleItems.Count);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_Should_Create_InstallmentNumbersFromOneToTermMonths()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var result = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        Assert.True(result.IsSuccess);

        var loanContract = result.Value!;
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        Assert.Equal(TermMonth, loanContract.ScheduleItems.Count);
        var installmentNumbers = loanContract.ScheduleItems.Select(x => x.InstallmentNumber).ToArray();
        Assert.Equal(
            Enumerable.Range(1, TermMonth),
            installmentNumbers);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_Should_CreateDueDatesMonthlyAfterStartDate()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var result = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        Assert.True(result.IsSuccess);

        var loanContract = result.Value!;
        
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        Assert.Equal(TermMonth, loanContract.ScheduleItems.Count);
        DateOnly[] dueDates = loanContract.ScheduleItems.Select(x => x.DueDate).ToArray();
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
        var result = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        Assert.True(result.IsSuccess);

        var loanContract = result.Value!;
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        Assert.Equal(loanContract.Amount, loanContract.TotalScheduledAmount);

    }
    
    [Fact]
    public void CreateFromApprovedApplication_Should_SetAllRequiredFields()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var result = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        Assert.True(result.IsSuccess);

        var loanContract = result.Value!;
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        Assert.Equal(loanApplication.Id, loanContract.LoanApplicationId);
        Assert.Equal(loanApplication.BorrowerId, loanContract.BorrowerId);
        Assert.Equal(loanApplication.RequestedAmount, loanContract.Amount);
        Assert.Equal(loanApplication.TermMonths, loanContract.TermMonths);
        Assert.Equal(StartDateContract, loanContract.StartDate);
        var firstScheduleItem = loanContract.ScheduleItems.Where(x => x.InstallmentNumber == 1)
            .Select(z => z.DueDate).First();
        var lastScheduleItem = loanContract.ScheduleItems
            .Single(x => x.InstallmentNumber == loanContract.ScheduleItems.Count);

        Assert.Equal(StartDateContract, loanContract.StartDate);
        Assert.Equal(StartDateContract.AddMonths(1), firstScheduleItem);
        Assert.Equal(StartDateContract.AddMonths(TermMonth), lastScheduleItem.DueDate);
        Assert.Equal(loanContract.Amount, loanContract.TotalScheduledAmount);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_ShouldFail_WhenAmountTooSmallForTerm()
    {
        var loanApplication = GenerateValidLoanApplicationWithTooSmallTerm();
        var result = LoanContract.CreateFromApprovedApplication(
            loanApplication,
            StartDateContract);

        Assert.True(result.IsFailed);
        Assert.Equal(LoanErrors.AmountTooSmallForTerm.Code, result.Error.Code);
        Assert.Equal(LoanErrors.AmountTooSmallForTerm.Type, result.Error.Type);
    }
    
    [Fact]
    public void BuildSchedule_EachInstallment_ShouldBePositive()
    {
        // arrange
        const int termMonths = 4;
        const decimal amount = 0.06m;

        var application = CreateApprovedLoanApplication(
            requestedAmount: amount,
            termMonths: termMonths);
        var approvedDate = DateOnly.FromDateTime( application.ApprovedAt.Value.UtcDateTime);
        Assert.NotNull(application.ApprovedAt);
        // act
        var result = LoanContract.CreateFromApprovedApplication(
            application,
            approvedDate);

        // assert
        Assert.True(result.IsSuccess);

        var contract = result.Value!;

        Assert.Equal(termMonths, contract.ScheduleItems.Count);

        Assert.All(
            contract.ScheduleItems,
            item => Assert.True(item.AmountDue > 0m));

        Assert.Equal(amount, contract.TotalScheduledAmount);
    }
    
    [Fact]
    public void BuildSchedule_ShouldRejectAmount_WhenCannotDistributePositiveInstallments()
    {
        // arrange
        const int termMonths = 4;
        const decimal amount = 0.03m;
        
        var application = CreateApprovedLoanApplication(
            requestedAmount: amount,
            termMonths: termMonths);
        var approvedDate = DateOnly.FromDateTime( application.ApprovedAt.Value.UtcDateTime);
        Assert.NotNull(application.ApprovedAt);
        // act
        var result = LoanContract.CreateFromApprovedApplication(
            application,
            approvedDate);

        // assert
        Assert.True(result.IsFailed);
        Assert.Equal(
            LoanErrors.AmountTooSmallForTerm.Code,
            result.Error!.Code);
        Assert.Equal(
            LoanErrors.AmountTooSmallForTerm.Type,
            result.Error.Type);
    }
    
    [Fact]
    public void BuildSchedule_ShouldPutRoundingDifferenceIntoLastInstallment()
    {
        // arrange
        const int termMonths = 3;
        const decimal amount = 1000m;

        var application = CreateApprovedLoanApplication(
            requestedAmount: amount,
            termMonths: termMonths);
        var approvedDate = DateOnly.FromDateTime( application.ApprovedAt.Value.UtcDateTime);
        Assert.NotNull(application.ApprovedAt);
        // act
        var result = LoanContract.CreateFromApprovedApplication(
            application,
            approvedDate);

        // assert
        Assert.True(result.IsSuccess);

        var contract = result.Value!;

        var orderedSchedule = contract.ScheduleItems
            .OrderBy(x => x.InstallmentNumber)
            .ToList();

        Assert.Equal(3, orderedSchedule.Count);

        Assert.Equal(333.33m, orderedSchedule[0].AmountDue);
        Assert.Equal(333.33m, orderedSchedule[1].AmountDue);
        Assert.Equal(333.34m, orderedSchedule[2].AmountDue);

        Assert.Equal(amount, contract.TotalScheduledAmount);
    }
    
    
    #endregion
   
    #region RegisterPayment
    [Fact]
    public void RegisterPayment_Should_AddPayment()
    {
        var amount = 1000;
        
        var loanContract = GenerateValidLoanContract();
        loanContract.RegisterPayment(StartDateContract.AddDays(1), amount,StartDateContract.ToUtcDateTimeOffset());
        
        Assert.NotNull(loanContract);
        Assert.NotEmpty(loanContract.Payments);
        var payment = loanContract.Payments.Single();
        Assert.NotNull(payment);
        Assert.Equal(StartDateContract.AddDays(1),payment.EffectiveDate);
        Assert.Equal(StartDateContract.ToUtcDateTimeOffset(),payment.RecordedAt);
        Assert.Equal(amount,payment.Amount);
        Assert.Equal(loanContract.Id,payment.LoanContractId);
    }
    
    
    [Fact]
    public void RegisterPayment_ShouldFail_WhenContractIsClosed()
    {
        var amount = 100000;
        var loanContract = GenerateValidLoanContract();
        var effectiveDate = StartDateContract.AddDays(1);
        loanContract.RegisterPayment(effectiveDate, amount, effectiveDate.ToUtcDateTimeOffset());
        var closeDate = new DateTimeOffset(StartDateContract.AddDays(1), TimeOnly.MinValue, TimeSpan.Zero);;
        loanContract.CloseLoanContract(closeDate);
        var resultPayment = loanContract.RegisterPayment(effectiveDate, amount, effectiveDate.ToUtcDateTimeOffset());
        
        Assert.True(resultPayment.IsFailed);
        Assert.Equal(LoanErrors.LoanContractIsClosed.Code,resultPayment.Error.Code);
        Assert.Equal(LoanErrors.LoanContractIsClosed.Type,resultPayment.Error.Type);
    }
    
    [Fact]
    public void RegisterPayment_ShouldFail_WhenPaymentDateIsDefault()
    {
        var amount = 100000;
        DateOnly paymentDate = default;
        var loanContract = GenerateValidLoanContract();
        var resultPayment = loanContract.RegisterPayment(paymentDate, amount, paymentDate.ToUtcDateTimeOffset());
   
        Assert.True(resultPayment.IsFailed);
        Assert.Equal(PaymentErrors.PaymentEffectiveDateEmpty.Code,resultPayment.Error.Code);
        Assert.Equal(PaymentErrors.PaymentEffectiveDateEmpty.Type,resultPayment.Error.Type);
        Assert.Empty(loanContract.Payments);
    }
    
    [Fact]
    public void RegisterPayment_ShouldFail_WhenPaymentDateBeforeStartDate()
    {
        var amount = 100000;
        DateOnly paymentDate = StartDateContract.AddDays(-1);
        var loanContract = GenerateValidLoanContract();
        var resultPayment = loanContract.RegisterPayment(paymentDate, amount, paymentDate.ToUtcDateTimeOffset());
   
        Assert.True(resultPayment.IsFailed);
        Assert.Equal(PaymentErrors.PaymentDateEarlierStartDateOfContract.Code,resultPayment.Error.Code);
        Assert.Equal(PaymentErrors.PaymentDateEarlierStartDateOfContract.Type,resultPayment.Error.Type);
        Assert.Empty(loanContract.Payments);
    }
    
    [Fact]
    public void RegisterPayment_ShouldFail_WhenAmountIsZero()
    {
        var amount = 0;
        DateOnly paymentDate = StartDateContract.AddDays(1);
        var loanContract = GenerateValidLoanContract();
        var resultPayment = loanContract.RegisterPayment(paymentDate, amount, paymentDate.ToUtcDateTimeOffset());
   
        Assert.True(resultPayment.IsFailed);
        Assert.Equal(PaymentErrors.PaymentAmountIsNegative.Code,resultPayment.Error.Code);
        Assert.Equal(PaymentErrors.PaymentAmountIsNegative.Type,resultPayment.Error.Type);
        Assert.Empty(loanContract.Payments);
    }
    
    [Fact]
    public void RegisterPayment_ShouldFail_WhenAmountIsNegative()
    {
        var amount = -100;
        DateOnly paymentDate = StartDateContract.AddDays(1);
        var loanContract = GenerateValidLoanContract();
        var resultPayment = loanContract.RegisterPayment(paymentDate, amount, paymentDate.ToUtcDateTimeOffset());
   
        Assert.True(resultPayment.IsFailed);
        Assert.Equal(PaymentErrors.PaymentAmountIsNegative.Code,resultPayment.Error.Code);
        Assert.Equal(PaymentErrors.PaymentAmountIsNegative.Type,resultPayment.Error.Type);
        Assert.Empty(loanContract.Payments);
    }
    
    [Fact]
    public void RegisterPayment_ShouldFail_WhenAmountGreaterThanRemainingAmount()
    {
        var amount = 200000;
        DateOnly paymentDate = StartDateContract.AddDays(1);
        var loanContract = GenerateValidLoanContract();
        var resultPayment = loanContract.RegisterPayment(paymentDate, amount, paymentDate.ToUtcDateTimeOffset());
   
        Assert.True(resultPayment.IsFailed);
        Assert.Equal(PaymentErrors.PaymentAmountIsGreaterThanRemainingAmount.Code,resultPayment.Error.Code);
        Assert.Equal(PaymentErrors.PaymentAmountIsGreaterThanRemainingAmount.Type,resultPayment.Error.Type);
        Assert.Empty(loanContract.Payments);
    }
    
    [Fact]
    public void RegisterPayment_ShouldDecreaseRemainingAmount()
    {
        const int amount = 10000;
        var remainingAmount  = RequestAmount - 10000;
        DateOnly paymentDate = StartDateContract.AddDays(1);
        var loanContract = GenerateValidLoanContract();
        var resultPayment = loanContract.RegisterPayment(paymentDate, amount, paymentDate.ToUtcDateTimeOffset());
   
        Assert.True(resultPayment.IsSuccess);
        Assert.Equal(remainingAmount,loanContract.RemainingAmount);
    }
    
    [Fact]
    public void RegisterPayment_ShouldFail_WhenLoanIsFullyPaidButNotClosed()
    {
        DateOnly paymentDate = StartDateContract.AddDays(1);
        var loanContract = GenerateValidLoanContract();
        loanContract.RegisterPayment(paymentDate, RequestAmount, paymentDate.ToUtcDateTimeOffset());
        var twoPaymentDate = paymentDate.AddDays(1);
        var result = loanContract.RegisterPayment(twoPaymentDate, 1, twoPaymentDate.ToUtcDateTimeOffset());

        Assert.True(result.IsFailed);
        Assert.Equal(LoanErrors.LoanIsPaidOff.Code, result.Error.Code);
        Assert.Equal(LoanErrors.LoanIsPaidOff.Type, result.Error.Type);
    }
    
    [Fact]
    public void RegisterPayment_ShouldIncrementVersion()
    {
        var contract = CreateValidLoanContract();

        var initialVersion = contract.Version;
        var effectiveDate = contract.StartDate.AddDays(1);
        var result = contract.RegisterPayment(
            effectiveDate,
            1000m,
            effectiveDate.ToUtcDateTimeOffset());

        Assert.True(result.IsSuccess);
        Assert.Equal(initialVersion + 1, contract.Version);
    }
    
    [Fact]
    public void RegisterPayment_ShouldNotIncrementVersion_WhenPaymentInvalid()
    {
        var contract = CreateValidLoanContract();

        var initialVersion = contract.Version;
        var effectiveDate = StartDateContract.AddDays(1);
        var result = contract.RegisterPayment(
            effectiveDate,
            -1000m,
            effectiveDate.ToUtcDateTimeOffset());

        Assert.True(result.IsFailed);
        Assert.Equal(initialVersion, contract.Version);
    }
    
    [Fact]
    public void CloseLoanContract_ShouldIncrementVersion()
    {
        var contract = CreateValidLoanContract();
        var effectiveDate = contract.StartDate.AddDays(1);
        contract.RegisterPayment(
            effectiveDate,
            contract.RemainingAmount,
            effectiveDate.ToUtcDateTimeOffset());

        var versionAfterPayment = contract.Version;
        var result = contract.CloseLoanContract(
            effectiveDate.ToUtcDateTimeOffset());

        Assert.True(result.IsSuccess);
        Assert.Equal(versionAfterPayment + 1, contract.Version);
    }
    
    

    #endregion

    #region DebtOn
    [Fact]
    public void DebtOn_ShouldBeZero_BeforeFirstDueDate()
    {
        DateOnly debtDate = StartDateContract.AddDays(-1);
        var loanContract = GenerateValidLoanContract();
        var result = loanContract.DebtOn(debtDate);
        Assert.True(result.IsSuccess);
        var debtOn = result.Value;
        Assert.Equal(0,debtOn);
    }
    
    [Fact]
    public void DebtOn_ShouldEqualDueAmount_WhenNoPaymentsAndFirstPaymentIsDue()
    {
        var loanContract = GenerateValidLoanContract();
        var scheduleItem = loanContract.ScheduleItems.Single(x => x.InstallmentNumber == 1);
        var result = loanContract.DebtOn(scheduleItem.DueDate);
        Assert.True(result.IsSuccess);
        var debtOn = result.Value;
        Assert.Equal(scheduleItem.AmountDue,debtOn);
    }
    
    [Fact]
    public void DebtOn_ShouldDecrease_WhenPaymentRegisteredBeforeDate()
    {
        const int amount = 1000;
        var loanContract = GenerateValidLoanContract();
        var scheduleItem = loanContract.ScheduleItems.Single(x => x.InstallmentNumber == 1);
        var effectiveDate = scheduleItem.DueDate.AddDays(-10);
        loanContract.RegisterPayment(effectiveDate, amount, effectiveDate.ToUtcDateTimeOffset());
        var result = loanContract.DebtOn(scheduleItem.DueDate);
        Assert.True(result.IsSuccess);
        var debtOn = result.Value;
        Assert.Equal(scheduleItem.AmountDue - amount,debtOn);
    }
    
    [Fact]
    public void DebtOn_ShouldIgnorePaymentsAfterGivenDate()
    {
        const int amount = 1000;
        var loanContract = GenerateValidLoanContract();
        
        var scheduleItem = loanContract.ScheduleItems.Single(x => x.InstallmentNumber == 1);
        var effectiveDate = scheduleItem.DueDate.AddDays(10);
        loanContract.RegisterPayment(effectiveDate, amount, effectiveDate.ToUtcDateTimeOffset());
        var result = loanContract.DebtOn(scheduleItem.DueDate);
        Assert.True(result.IsSuccess);
        var debtOn = result.Value;
        Assert.Equal(scheduleItem.AmountDue,debtOn);
    }
    
    [Fact]
    public void DebtOn_ShouldIgnoreScheduleItemsAfterGivenDate()
    {
        var loanContract = GenerateValidLoanContract();
        var scheduleItemFirst = loanContract.ScheduleItems.Single(x => x.InstallmentNumber == 1);
        var scheduleItemSecond = loanContract.ScheduleItems.Single(x => x.InstallmentNumber == 2);
        var result = loanContract.DebtOn(scheduleItemFirst.DueDate);
        Assert.True(result.IsSuccess);
        var debtOn = result.Value;
        Assert.Equal(scheduleItemFirst.AmountDue,debtOn);
        Assert.NotEqual(scheduleItemFirst.AmountDue + scheduleItemSecond.AmountDue,debtOn);
    }
    
    [Fact]
    public void DebtOn_ShouldCarryAdvancePaymentToNextDueDate()
    {
        const int amount = 2000;
        var loanContract = GenerateValidLoanContract();
        var scheduleItem = loanContract.ScheduleItems.Single(x => x.InstallmentNumber == 1);
        var scheduleItemNext = loanContract.ScheduleItems.Single(x => x.InstallmentNumber == 2);
        var effectiveDate = scheduleItem.DueDate;
        loanContract.RegisterPayment(effectiveDate, amount,effectiveDate.ToUtcDateTimeOffset());
        var resultFirst = loanContract.DebtOn(scheduleItem.DueDate);
        Assert.True(resultFirst.IsSuccess);
        var debtOn = resultFirst.Value;
        Assert.Equal(0,debtOn);
        
        var resultNext = loanContract.DebtOn(scheduleItemNext.DueDate);
        Assert.True(resultNext.IsSuccess);
        var debtOnNext = resultNext.Value;
        Assert.Equal(scheduleItemNext.AmountDue - (amount - scheduleItem.AmountDue ),debtOnNext);
    }
    
    [Fact]
    public void DebtOn_ShouldFail_WhenDateIsDefault()
    {
        var loanContract = GenerateValidLoanContract();

        var result = loanContract.DebtOn(default);

        Assert.True(result.IsFailed);
        Assert.Equal(PaymentErrors.PaymentEffectiveDateEmpty.Code, result.Error.Code);
        Assert.Equal(PaymentErrors.PaymentEffectiveDateEmpty.Type, result.Error.Type);
    }
    
    
    
    [Fact]
    public void DebtOn_ShouldIncludeAllDueScheduleItems_WhenNoPaymentsWereMade()
    {
        var loanContract = GenerateValidLoanContract();
        var scheduleItemFirst = loanContract.ScheduleItems.Single(x => x.InstallmentNumber == 1);
        var scheduleItemSecond = loanContract.ScheduleItems.Single(x => x.InstallmentNumber == 2);
        var result = loanContract.DebtOn(scheduleItemSecond.DueDate);
        Assert.True(result.IsSuccess);
        var debtOn = result.Value;
        Assert.Empty(loanContract.Payments);
        Assert.Equal(scheduleItemFirst.AmountDue + scheduleItemSecond.AmountDue,debtOn);
    }
    
    #endregion

    #region CloseContract
    
    [Fact]
    public void CloseLoanContract_ShouldFail_WhenContractHasRemainingAmount()
    {
        const int amount = 10000;
        DateOnly paymentDate = StartDateContract.AddDays(1);
        var loanContract = GenerateValidLoanContract();
        loanContract.RegisterPayment(paymentDate, amount, paymentDate.ToUtcDateTimeOffset());
        var resultCloseContract = loanContract.CloseLoanContract(paymentDate.ToUtcDateTimeOffset());
   
        Assert.True(resultCloseContract.IsFailed);
        Assert.Equal(PaymentErrors.ExistNotPaidOffPayment.Code,resultCloseContract.Error.Code);
        Assert.Equal(PaymentErrors.ExistNotPaidOffPayment.Type,resultCloseContract.Error.Type);
        Assert.Equal(LoanContractStatus.Active,loanContract.Status);
        Assert.Null(loanContract.CloseDate);
    }
    
    [Fact]
    public void CloseLoanContract_ShouldClose_WhenFullyPaid()
    {
        var amount = 100000;
        DateOnly paymentDate = StartDateContract.AddDays(1);
        var loanContract = GenerateValidLoanContract();
        loanContract.RegisterPayment(paymentDate, amount,paymentDate.ToUtcDateTimeOffset());
        var resultCloseContract = loanContract.CloseLoanContract(paymentDate.ToUtcDateTimeOffset());
   
        Assert.True(resultCloseContract.IsSuccess);
        Assert.Equal(LoanContractStatus.Closed,loanContract.Status);
        Assert.Equal(paymentDate,DateOnly.FromDateTime(loanContract.CloseDate.Value.UtcDateTime));
    }
    
    [Fact]
    public void CloseLoanContract_ShouldFail_WhenAlreadyClosed()
    {
        var amount = 100000;
        DateOnly paymentDate = StartDateContract.AddDays(1);
        var loanContract = GenerateValidLoanContract();
        loanContract.RegisterPayment(paymentDate, amount,paymentDate.ToUtcDateTimeOffset());
        loanContract.CloseLoanContract(paymentDate.ToUtcDateTimeOffset());
        var againTryCloseContract = loanContract.CloseLoanContract(paymentDate.AddDays(1).ToUtcDateTimeOffset());
   
        Assert.True(againTryCloseContract.IsFailed);
        Assert.Equal(LoanErrors.LoanContractIsClosed.Code ,againTryCloseContract.Error.Code);
        Assert.Equal(LoanErrors.LoanContractIsClosed.Type ,againTryCloseContract.Error.Type);
        Assert.Equal(LoanContractStatus.Closed,loanContract.Status);
        Assert.Equal(paymentDate,DateOnly.FromDateTime(loanContract.CloseDate.Value.UtcDateTime));
    }
    
    [Fact]
    public void CloseLoanContract_ShouldFail_WhenCloseDateBeforeStartDate()
    {
        var amount = 100000;
        DateOnly paymentDate = StartDateContract.AddDays(1);
        var loanContract = GenerateValidLoanContract();
        loanContract.RegisterPayment(paymentDate, amount,paymentDate.ToUtcDateTimeOffset());
        var resultCloseContract = loanContract.CloseLoanContract(StartDateContract.AddDays(-1).ToUtcDateTimeOffset());
   
        Assert.True(resultCloseContract.IsFailed);
        Assert.Equal(LoanErrors.LoanContractClosedDateEarlierStartDate.Code ,resultCloseContract.Error.Code);
        Assert.Equal(LoanErrors.LoanContractClosedDateEarlierStartDate.Type ,resultCloseContract.Error.Type);
        Assert.Equal(LoanContractStatus.Active,loanContract.Status);
        Assert.Null(loanContract.CloseDate);

    }
    
    [Fact]
    public void CloseLoanContract_ShouldFail_WhenCloseDateIsDefault()
    {
        var amount = 100000;
        DateOnly paymentDate = StartDateContract.AddDays(1);
        DateTimeOffset closedDate = default;
        var loanContract = GenerateValidLoanContract();
        loanContract.RegisterPayment(paymentDate, amount,paymentDate.ToUtcDateTimeOffset());
        var resultCloseContract = loanContract.CloseLoanContract(closedDate);
   
        Assert.True(resultCloseContract.IsFailed);
        Assert.Equal(LoanErrors.LoanContractClosedDateIsEmpty.Code  ,resultCloseContract.Error.Code);
        Assert.Equal(LoanErrors.LoanContractClosedDateIsEmpty.Type  ,resultCloseContract.Error.Type);
        Assert.Equal(LoanContractStatus.Active,loanContract.Status);
        Assert.Null(loanContract.CloseDate);

    }
    
    [Fact]
    public void CloseLoanContract_ShouldFail_WhenCloseDateBeforeLastPaymentDate()
    {
        var loanContract = GenerateValidLoanContract();

        var paymentDate = StartDateContract.AddMonths(2);
        var closeDate = StartDateContract.AddDays(1);

        loanContract.RegisterPayment(paymentDate, RequestAmount,paymentDate.ToUtcDateTimeOffset());

        var result = loanContract.CloseLoanContract(closeDate.ToUtcDateTimeOffset());

        Assert.True(result.IsFailed);
        Assert.Equal(
            LoanErrors.LoanContractClosedDateEarlierLastPaymentDate.Code,
            result.Error.Code);
        Assert.Equal(
            LoanErrors.LoanContractClosedDateEarlierLastPaymentDate.Type,
            result.Error.Type);

        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        Assert.Null(loanContract.CloseDate);
    }
    

    #endregion

    #region Private
    private static LoanApplication GenerateSubmittedLoanApplication()
    {
        DateTimeOffset submittedDate = TestUtils.UtcDate(2000, 2, 2);
        var loanApplication = GenerateDraftLoanApplication();
        loanApplication.Submit(submittedDate);
        
        return loanApplication;
    }

    private static LoanApplication GenerateApprovedLoanApplication()
    {
        DateTimeOffset submittedDate = TestUtils.UtcDate(2000, 2, 2);
        var loanApplication = GenerateDraftLoanApplication();
        loanApplication.Submit(submittedDate);
        loanApplication.Approve(ApproveDateLoanApplication);
        
        return loanApplication;
    }
    
    private static LoanApplication GenerateRejectedLoanApplication()
    {
        DateTimeOffset submittedDate = TestUtils.UtcDate(2000, 2, 2);
        DateTimeOffset rejectedDate = TestUtils.UtcDate(2000, 2, 2);
        var loanApplication = GenerateDraftLoanApplication();
        loanApplication.Submit(submittedDate);
        loanApplication.Reject(rejectedDate,"test reason");
        
        return loanApplication;
    }
    
    private static LoanApplication GenerateDraftLoanApplication()
    {
        Guid borrowerId = new Guid("26266E77-4955-4F8C-8CE5-E78CD06BEA62");
        DateTimeOffset createdDate = TestUtils.UtcDate(2000, 2, 1);
        var result =   LoanApplication.Create(borrowerId,TermMonth,RequestAmount,createdDate,"abc");
        Assert.True(result.IsSuccess);
        return result.Value!;
    }
    private static LoanApplication GenerateValidLoanApplicationWithTooSmallTerm()
    {
        Guid borrowerId = new Guid("26266E77-4955-4F8C-8CE5-E78CD06BEA62");
        DateTimeOffset createdDate = TestUtils.UtcDate(2000, 2, 1);
        var result = LoanApplication.Create(
            borrowerId,
            60,
            0.50m,
            createdDate,
            "abc");
        Assert.True(result.IsSuccess);
        var application = result.Value!;
        application.Submit(createdDate.AddDays(1));
        application.Approve(createdDate.AddDays(2));

        
        return application;
    }
    
    private static LoanContract GenerateValidLoanContract()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var result = LoanContract.CreateFromApprovedApplication(
            loanApplication,
            StartDateContract);

        Assert.True(result.IsSuccess);

        return result.Value!;
    }
    private static LoanApplication CreateApprovedLoanApplication(
        decimal requestedAmount,
        int termMonths)
    {
        var createdAt = TestUtils.UtcDate(2026, 1, 1);
        var submittedAt = createdAt.AddDays(1);
        var approvedAt = submittedAt.AddDays(1);

        var createResult = LoanApplication.Create(
            borrowerId: Guid.NewGuid(),
            termMonths: termMonths,
            requestedAmount: requestedAmount,
            createdAt: createdAt,
            idempotencyKey:"abc");

        Assert.True(createResult.IsSuccess);

        var application = createResult.Value!;

        var submitResult = application.Submit(submittedAt);
        Assert.True(submitResult.IsSuccess);

        var approveResult = application.Approve(approvedAt);
        Assert.True(approveResult.IsSuccess);

        return application;
    }
    private static LoanContract CreateValidLoanContract()
    {
        var application = CreateApprovedLoanApplication(100_000m,12);

        var startDate = application.ApprovedAt!.Value.AddDays(1);
        var dateOnly = DateOnly.FromDateTime(startDate.UtcDateTime);
        var result = LoanContract.CreateFromApprovedApplication(
            application,
            dateOnly);

        Assert.True(result.IsSuccess);

        return result.Value!;
    }
    

    #endregion
    
}