using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;
using LoanProcessing.Testing.Builders;
using LoanProcessing.Testing.Common;

namespace LoanProcessing.Domain.Tests;


public class LoanContractTests
{
    public static IEnumerable<object[]> BoundaryDates => new List<object[]>
    {
        new object[] { new DateOnly(2023, 1, 31) },  
        new object[] { new DateOnly(2024, 02, 29) }, // високосный  
        new object[] { new DateOnly(2023, 11, 30) }, 
        new object[] { new DateOnly(2023, 7, 15) }  
    };

    #region CreateContract
    [Fact]
    public void CreateFromApprovedApplication_Should_CreateActiveContract()
    {
        var loanApplication = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();
        var result = LoanContract.CreateFromApprovedApplication(loanApplication,TestDates.ContractStartDate);
        Assert.True(result.IsSuccess);
        var loanContract = result.Value!;

        Assert.NotNull(loanContract);
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_ShouldFail_WhenLoanApplicationIsDraft()
    {
        var loanApplication = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(TestTime.CreatedAt)
            .Build();
        var result = LoanContract.CreateFromApprovedApplication(loanApplication,TestDates.ContractStartDate);
        
        Assert.True(result.IsFailed);
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid.Code, result.Error.Code);
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid.Type, result.Error.Type);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_ShouldFail_WhenApplicationIsSubmitted()
    {
        var loanApplication = LoanApplicationBuilder
            .Submitted()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .Build();
        var result = LoanContract.CreateFromApprovedApplication(loanApplication,TestDates.ContractStartDate);
        Assert.True(result.IsFailed);
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid.Code, result.Error.Code);
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid.Type, result.Error.Type);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_ShouldFail_WhenApplicationIsRejected()
    {
        var loanApplication = LoanApplicationBuilder
            .Rejected()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithRejectedAt(TestTime.RejectedAt)
            .WithRejectionReason("test reason")
            .Build();
        var result = LoanContract.CreateFromApprovedApplication(loanApplication,TestDates.ContractStartDate);
        
        Assert.True(result.IsFailed);
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid.Code, result.Error.Code);
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid.Type, result.Error.Type);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_ShouldFail_WhenStartDateIsDefault()
    {
        var loanApplication = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(TestTime.CreatedAt)
            .Build();
        var result =  LoanContract.CreateFromApprovedApplication(loanApplication,default);
        
        Assert.True(result.IsFailed);
        Assert.Equal(LoanErrors.StartDateEmpty.Code, result.Error.Code);
        Assert.Equal(LoanErrors.StartDateEmpty.Type, result.Error.Type);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_ShouldFail_WhenStartDateBeforeApprovedAt()
    {
        var loanApplication = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();

        var result = LoanContract.CreateFromApprovedApplication(loanApplication,TestDates.ContractStartDate.AddDays(-2));
        
        Assert.True(result.IsFailed);
        Assert.Equal(LoanErrors.StartDateInvalid.Code, result.Error.Code);
        Assert.Equal(LoanErrors.StartDateInvalid.Type, result.Error.Type);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_Should_CreateScheduleWithTermMonthsCount()
    {
        var loanApplication = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();
        var result = LoanContract.CreateFromApprovedApplication(loanApplication,TestDates.ContractStartDate);
        Assert.True(result.IsSuccess);

        var loanContract = result.Value!;
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        Assert.NotEmpty(loanContract.ScheduleItems);
        Assert.Equal(loanApplication.TermMonths, loanContract.ScheduleItems.Count);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_Should_Create_InstallmentNumbersFromOneToTermMonths()
    {
        var loanApplication = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();
        var result = LoanContract.CreateFromApprovedApplication(loanApplication,TestDates.ContractStartDate);
        Assert.True(result.IsSuccess);

        var loanContract = result.Value!;
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        Assert.Equal(loanApplication.TermMonths, loanContract.ScheduleItems.Count);
        var installmentNumbers = loanContract.ScheduleItems.Select(x => x.InstallmentNumber).ToArray();
        Assert.Equal(
            Enumerable.Range(1, loanApplication.TermMonths),
            installmentNumbers);
    }
    
    [Theory]
    [MemberData(nameof(BoundaryDates))]
    public void CreateFromApprovedApplication_Should_CreateDueDatesMonthlyAfterStartDate(
        DateOnly startDate)
    {
        var approvedAt = startDate
            .AddDays(-1)
            .ToUtcDateTimeOffset();

        var application = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(approvedAt.AddDays(-2))
            .WithSubmittedAt(approvedAt.AddDays(-1))
            .WithApprovedAt(approvedAt)
            .Build();

        var result =
            LoanContract.CreateFromApprovedApplication(
                application,
                startDate);

        Assert.True(result.IsSuccess, result.Error?.Message);

        for (var i = 1; i <= application.TermMonths; i++)
        {
            var item = result.Value!.ScheduleItems
                .Single(x => x.InstallmentNumber == i);

            Assert.Equal(startDate.AddMonths(i), item.DueDate);
        }
    }
    
    [Fact]
    public void CreateFromApprovedApplication_Should_CreateScheduleWithTotalAmountEqualToContractAmount()
    {
        var loanApplication = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();
        var result = LoanContract.CreateFromApprovedApplication(loanApplication,TestDates.ContractStartDate);
        Assert.True(result.IsSuccess);

        var loanContract = result.Value!;
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        Assert.Equal(loanContract.Amount, loanContract.TotalScheduledAmount);

    }
    
    [Fact]
    public void CreateFromApprovedApplication_Should_SetAllRequiredFields()
    {
        var loanApplication = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();
        var result = LoanContract.CreateFromApprovedApplication(loanApplication,TestDates.ContractStartDate);
        Assert.True(result.IsSuccess);

        var loanContract = result.Value!;
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        Assert.Equal(loanApplication.Id, loanContract.LoanApplicationId);
        Assert.Equal(loanApplication.BorrowerId, loanContract.BorrowerId);
        Assert.Equal(loanApplication.RequestedAmount, loanContract.Amount);
        Assert.Equal(loanApplication.TermMonths, loanContract.TermMonths);
        Assert.Equal(TestDates.ContractStartDate, loanContract.StartDate);
        var firstScheduleItem = loanContract.ScheduleItems.Where(x => x.InstallmentNumber == 1)
            .Select(z => z.DueDate).First();
        var lastScheduleItem = loanContract.ScheduleItems
            .Single(x => x.InstallmentNumber == loanContract.ScheduleItems.Count);
        
        Assert.Equal(TestDates.ContractStartDate.AddMonths(1), firstScheduleItem);
        Assert.Equal(TestDates.ContractStartDate.AddMonths(loanApplication.TermMonths), lastScheduleItem.DueDate);
        Assert.Equal(loanContract.Amount, loanContract.TotalScheduledAmount);
    }
    
    [Fact]
    public void Create_ShouldFail_WhenAmountTooSmallForTerm()
    {
        // arrange
        const int termMonths = 4;
        const decimal amount = 0.03m; // 4 * 0.01 = 0.04 минимум, а у нас 0.03
    
        // act
        var result = LoanApplication.Create(
            borrowerId: Guid.NewGuid(),
            termMonths: termMonths,
            requestedAmount: amount,
            createdAt: TestTime.CreatedAt,
            idempotencyKey: "test-key");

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
    public void BuildSchedule_EachInstallment_ShouldBePositive()
    {
        // arrange
        const int termMonths = 4;
        const decimal amount = 0.06m;

        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(amount)
            .WithTermMonths(termMonths)
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();

        // act
        var result = LoanContract.CreateFromApprovedApplication(
            application,
            TestDates.ContractStartDate);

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
    public void BuildSchedule_ShouldPutRoundingDifferenceIntoLastInstallment()
    {
        // arrange
        const int termMonths = 3;
        const decimal amount = 1000m;

        var application =  LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(amount)
            .WithTermMonths(termMonths)
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();
       
        // act
        var result = LoanContract.CreateFromApprovedApplication(
            application,
            TestDates.ContractStartDate);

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
    
    [Theory]
    [InlineData(1)]
    [InlineData(12)]
    [InlineData(360)]
    public void CreateFromApprovedApplication_ShouldFail_WhenStartDateIsTooLate(
        int termMonths)
    {
        var maxStartDate = DateOnly.MaxValue.AddMonths(-termMonths);
        var tooLateStartDate = maxStartDate.AddDays(1);

        var application = LoanApplicationBuilder
            .Approved()
            .WithTermMonths(termMonths)
            .Build();

        var result = LoanContract.CreateFromApprovedApplication(
            application,
            tooLateStartDate);

        Assert.True(result.IsFailed);
        Assert.Equal(
            LoanErrors.StartDateTooLate.Code,
            result.Error!.Code);
        Assert.Equal(
            LoanErrors.StartDateTooLate.Type,
            result.Error.Type);
    }
    
    [Theory]
    [InlineData(1)]
    [InlineData(12)]
    [InlineData(360)]
    public void CreateFromApprovedApplication_ShouldSucceed_WhenStartDateIsMaxAllowed(
        int termMonths)
    {
        var maxStartDate = DateOnly.MaxValue.AddMonths(-termMonths);

        var application = LoanApplicationBuilder
            .Approved()
            .WithTermMonths(termMonths)
            .Build();

        var result = LoanContract.CreateFromApprovedApplication(
            application,
            maxStartDate);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(termMonths, result.Value!.ScheduleItems.Count);
    }
    
    
    #endregion
   
    #region RegisterPayment
    [Fact]
    public void RegisterPayment_Should_AddPayment()
    {
        const int amount = 1000;
        const string idempotencyKey = "abc";
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();
        
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
        var result = loanContract.RegisterPayment(TestDates.PaymentEffectiveDate, amount,TestTime.PaymentRecordedAt,idempotencyKey);
        Assert.True(result.IsSuccess, result.Error?.Message);
        
        Assert.NotNull(loanContract);
        Assert.NotEmpty(loanContract.Payments);
        var payment = loanContract.Payments.Single();
        Assert.NotNull(payment);
        Assert.Equal(TestDates.PaymentEffectiveDate,payment.EffectiveDate);
        Assert.Equal(TestTime.PaymentRecordedAt,payment.RecordedAt);
        Assert.Equal(amount,payment.Amount);
        Assert.Equal(loanContract.Id,payment.LoanContractId);
    }
    
    [Fact]
    public void RegisterPayment_Should_Fail_WhenRecordedAtIsNotUtc()
    {
        const int amount = 1000;
        const string idempotencyKey = "abc";
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();
    
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
        
        // UTC время будет 15:00 (то есть 2026-02-04), что проходит проверку на "будущую дату"
        var createdAtTimeZonePlus3 = new DateTimeOffset(
            2026, 2, 4, 18, 0, 0, 
            new TimeSpan(3, 0, 0));
        
        var result = loanContract.RegisterPayment(TestDates.PaymentEffectiveDate, amount, createdAtTimeZonePlus3, idempotencyKey);
    
        Assert.True(result.IsFailed);
        Assert.Equal(LoanErrors.RecordedAtMustBeUtc.Code, result.Error.Code);
        Assert.Equal(LoanErrors.RecordedAtMustBeUtc.Type, result.Error.Type);
    }
    
    [Fact]
    public void RegisterPayment_ShouldFail_WhenContractIsClosed()
    {
        const int amount = 100000;
        const string idempotencyKey = "abc";
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();        
        var loanContract = LoanContractBuilder
            .Closed(application)
            .Build();
        
        var resultPayment = loanContract.RegisterPayment(TestDates.PaymentEffectiveDate, amount, TestTime.PaymentRecordedAt,idempotencyKey);
        
        Assert.True(resultPayment.IsFailed);
        Assert.Equal(LoanErrors.LoanContractIsClosed.Code,resultPayment.Error.Code);
        Assert.Equal(LoanErrors.LoanContractIsClosed.Type,resultPayment.Error.Type);
    }
    
    [Fact]
    public void RegisterPayment_ShouldFail_WhenPaymentDateIsDefault()
    {
        const int amount = 100000;
        const string idempotencyKey = "abc";
        DateOnly paymentDate = default;
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();      
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
        var resultPayment = loanContract.RegisterPayment(paymentDate, amount, TestTime.PaymentRecordedAt,idempotencyKey);
   
        Assert.True(resultPayment.IsFailed);
        Assert.Equal(PaymentErrors.PaymentEffectiveDateEmpty.Code,resultPayment.Error.Code);
        Assert.Equal(PaymentErrors.PaymentEffectiveDateEmpty.Type,resultPayment.Error.Type);
        Assert.Empty(loanContract.Payments);
    }
    
    [Fact]
    public void RegisterPayment_ShouldFail_WhenPaymentDateBeforeStartDate()
    {
        const int amount = 100000;
        const string idempotencyKey = "abc";
        DateOnly paymentDate = TestDates.ContractStartDate.AddDays(-1);
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();      
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
        var resultPayment = loanContract.RegisterPayment(paymentDate, amount, TestTime.PaymentRecordedAt,idempotencyKey);
   
        Assert.True(resultPayment.IsFailed);
        Assert.Equal(PaymentErrors.PaymentDateEarlierStartDateOfContract.Code,resultPayment.Error.Code);
        Assert.Equal(PaymentErrors.PaymentDateEarlierStartDateOfContract.Type,resultPayment.Error.Type);
        Assert.Empty(loanContract.Payments);
    }
    
    [Fact]
    public void RegisterPayment_ShouldFail_WhenAmountIsZero()
    {
        var amount = 0;
        const string idempotencyKey = "abc";
        DateOnly paymentDate = TestDates.PaymentEffectiveDate;
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();      
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
        var resultPayment = loanContract.RegisterPayment(paymentDate, amount, TestTime.PaymentRecordedAt,idempotencyKey);
   
        Assert.True(resultPayment.IsFailed);
        Assert.Equal(PaymentErrors.PaymentAmountIsNegative.Code,resultPayment.Error.Code);
        Assert.Equal(PaymentErrors.PaymentAmountIsNegative.Type,resultPayment.Error.Type);
        Assert.Empty(loanContract.Payments);
    }
    
    [Fact]
    public void RegisterPayment_ShouldFail_WhenAmountIsNegative()
    {
        const int amount = -100;
        const string idempotencyKey = "abc";
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();      
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
        var resultPayment = loanContract.RegisterPayment(TestDates.PaymentEffectiveDate, amount, TestTime.PaymentRecordedAt,idempotencyKey);
   
        Assert.True(resultPayment.IsFailed);
        Assert.Equal(PaymentErrors.PaymentAmountIsNegative.Code,resultPayment.Error.Code);
        Assert.Equal(PaymentErrors.PaymentAmountIsNegative.Type,resultPayment.Error.Type);
        Assert.Empty(loanContract.Payments);
    }
    
    [Fact]
    public void RegisterPayment_ShouldFail_WhenAmountGreaterThanRemainingAmount()
    {
        const int amount = 200000;
        const string idempotencyKey = "abc";
        var paymentDate = TestDates.PaymentEffectiveDate;
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();      
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
        var resultPayment = loanContract.RegisterPayment(paymentDate, amount, TestTime.PaymentRecordedAt,idempotencyKey);
   
        Assert.True(resultPayment.IsFailed);
        Assert.Equal(PaymentErrors.PaymentAmountIsGreaterThanRemainingAmount.Code,resultPayment.Error.Code);
        Assert.Equal(PaymentErrors.PaymentAmountIsGreaterThanRemainingAmount.Type,resultPayment.Error.Type);
        Assert.Empty(loanContract.Payments);
    }
    
    [Fact]
    public void RegisterPayment_ShouldDecreaseRemainingAmount()
    {
        const int requestedAmount = 12000;
        const int paymentAmount = 10000;
        const string idempotencyKey = "abc";
        const int remainingAmount = requestedAmount - paymentAmount;
        var paymentDate =TestDates.ContractStartDate.AddDays(1);
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();      
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
        var resultPayment = loanContract.RegisterPayment(paymentDate, paymentAmount, TestTime.PaymentRecordedAt,idempotencyKey);
   
        Assert.True(resultPayment.IsSuccess);
        Assert.Equal(remainingAmount,loanContract.RemainingAmount);
    }
    
    [Fact]
    public void RegisterPayment_ShouldFail_WhenLoanIsFullyPaidButNotClosed()
    {
        const string idempotencyKey = "abc";
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();      
        var loanContract = LoanContractBuilder
            .FullyPaid(application)
            .Build();
        var result = loanContract.RegisterPayment(TestDates.PaymentEffectiveDate, 1, TestTime.PaymentRecordedAt.AddDays(1),idempotencyKey);

        Assert.True(result.IsFailed);
        Assert.Equal(LoanErrors.LoanIsPaidOff.Code, result.Error.Code);
        Assert.Equal(LoanErrors.LoanIsPaidOff.Type, result.Error.Type);
    }
    
    [Fact]
    public void RegisterPayment_ShouldIncrementVersion()
    {
        const string idempotencyKey = "abc";
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();      
        var contract = LoanContractBuilder
            .Active(application)
            .Build();

        var initialVersion = contract.Version;
        var effectiveDate = contract.StartDate.AddDays(1);
        var result = contract.RegisterPayment(
            effectiveDate,
            1000m,
            effectiveDate.ToUtcDateTimeOffset(),
            idempotencyKey);

        Assert.True(result.IsSuccess);
        Assert.Equal(initialVersion + 1, contract.Version);
    }
    
    [Fact]
    public void RegisterPayment_ShouldFail_WhenRecordedAtIsDefault()
    {
        const string idempotencyKey = "abc";
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();      
        var contract = LoanContractBuilder
            .Active(application)
            .Build();

        var result = contract.RegisterPayment(
            contract.StartDate,
            100m,
            default,
            idempotencyKey);

        Assert.True(result.IsFailed);
        Assert.Equal(PaymentErrors.PaymentRecordedAtEmpty.Code, result.Error!.Code);
        Assert.Empty(contract.Payments);
    }
    
    [Fact]
    public void RegisterPayment_ShouldNotIncrementVersion_WhenPaymentInvalid()
    {
        
        const string idempotencyKey = "abc";
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();      
        var contract = LoanContractBuilder
            .Active(application)
            .Build();

        var initialVersion = contract.Version;
        var effectiveDate = TestDates.PaymentEffectiveDate.AddDays(1);
        var result = contract.RegisterPayment(
            effectiveDate,
            -1000m,
            TestTime.PaymentRecordedAt,
            idempotencyKey);

        Assert.True(result.IsFailed);
        Assert.Equal(initialVersion, contract.Version);
    }
    
    [Fact]
    public void CloseLoanContract_ShouldIncrementVersion()
    {
        const string idempotencyKey = "abc";
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();      
        var contract = LoanContractBuilder
            .Active(application)
            .Build();
        var effectiveDate = contract.StartDate.AddDays(1);
        contract.RegisterPayment(
            effectiveDate,
            contract.RemainingAmount,
            TestTime.PaymentRecordedAt,
            idempotencyKey);

        var versionAfterPayment = contract.Version;
        var result = contract.CloseLoanContract(
            effectiveDate.ToUtcDateTimeOffset());

        Assert.True(result.IsSuccess);
        Assert.Equal(versionAfterPayment + 1, contract.Version);
    }
    
    [Fact]
    public void RegisterPayment_ShouldFail_WhenEffectiveDateIsAfterRecordedAt()
    {
        // Arrange
        const string idempotencyKey = "abc";
        const decimal amount = 1_000m;
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();

        // Платёж "завтра", а регистрация "сегодня"
        var futureEffectiveDate = TestTime.PaymentRecordedAt.AddDays(1);
        var effectiveDateOnly = DateOnly.FromDateTime(futureEffectiveDate.UtcDateTime);

        // Act
        var result = loanContract.RegisterPayment(
            effectiveDateOnly,
            amount,
            TestTime.PaymentRecordedAt, // recordedAt раньше effectiveDate
            idempotencyKey);

        // Assert
        Assert.True(result.IsFailed);
        Assert.Equal(
            PaymentErrors.PaymentEffectiveDateInFuture.Code,
            result.Error!.Code);
        Assert.Equal(
            PaymentErrors.PaymentEffectiveDateInFuture.Type,
            result.Error.Type);
        Assert.Empty(loanContract.Payments);
    }
    
    

    #endregion

    #region DebtOn
    [Fact]
    public void DebtOn_ShouldBeZero_BeforeFirstDueDate()
    {
        var debtDate = TestDates.ContractStartDate.AddDays(1);
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();      
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
        var result = loanContract.DebtOn(debtDate);
        Assert.True(result.IsSuccess);
        var debtOn = result.Value;
        Assert.Equal(0,debtOn);
    }
    
    [Fact]
    public void DebtOn_ShouldEqualDueAmount_WhenNoPaymentsAndFirstPaymentIsDue()
    {
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();      
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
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
        const string idempotencyKey = "abc";
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();      
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
        var scheduleItem = loanContract.ScheduleItems.Single(x => x.InstallmentNumber == 1);
        var effectiveDate = scheduleItem.DueDate.AddDays(-10); // 2026-01-25
    
        // Используем дату регистрации, которая >= effectiveDate
        loanContract.RegisterPayment(effectiveDate, amount, TestTime.PaymentRecordedAt, idempotencyKey);
    
        var result = loanContract.DebtOn(scheduleItem.DueDate);
        Assert.True(result.IsSuccess);
        var debtOn = result.Value;
        Assert.Equal(scheduleItem.AmountDue - amount, debtOn);
    }
    
    [Fact]
    public void DebtOn_ShouldIgnorePaymentsAfterGivenDate()
    {
        const int amount = 1000;
        const string idempotencyKey = "abc";
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();      
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
    
        var scheduleItem = loanContract.ScheduleItems.Single(x => x.InstallmentNumber == 1);
        var effectiveDate = scheduleItem.DueDate.AddDays(10); // 2026-02-14
    
        // Создаём recordedAt, который >= effectiveDate и имеет Offset == 0
        var recordedAt = new DateTimeOffset(effectiveDate.Year, effectiveDate.Month, effectiveDate.Day, 12, 0, 0, TimeSpan.Zero);
        var registerResult = loanContract.RegisterPayment(effectiveDate, amount, recordedAt, idempotencyKey);
        Assert.True(registerResult.IsSuccess, registerResult.Message);

        var payment = Assert.Single(loanContract.Payments);
        Assert.Equal(effectiveDate, payment.EffectiveDate);

        var debtResult = loanContract.DebtOn(scheduleItem.DueDate);

        Assert.True(debtResult.IsSuccess);
        Assert.Equal(scheduleItem.AmountDue, debtResult.Value);
    }
    
    [Fact]
    public void DebtOn_ShouldIgnoreScheduleItemsAfterGivenDate()
    {
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();      
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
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
        const string idempotencyKey = "abc";
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();      
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
        var scheduleItem = loanContract.ScheduleItems.Single(x => x.InstallmentNumber == 1);
        var scheduleItemNext = loanContract.ScheduleItems.Single(x => x.InstallmentNumber == 2);
        var effectiveDate = scheduleItem.DueDate;
        loanContract.RegisterPayment(effectiveDate, amount,TestTime.CreatedAt.AddMonths(2),idempotencyKey);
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
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();      
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();

        var result = loanContract.DebtOn(default);

        Assert.True(result.IsFailed);
        Assert.Equal(PaymentErrors.PaymentEffectiveDateEmpty.Code, result.Error.Code);
        Assert.Equal(PaymentErrors.PaymentEffectiveDateEmpty.Type, result.Error.Type);
    }
    
    [Fact]
    public void DebtOn_ShouldIncludeAllDueScheduleItems_WhenNoPaymentsWereMade()
    {
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();      
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();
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
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();      
        var loanContract = LoanContractBuilder
            .Active(application)
            .WithPayment(TestDates.PaymentEffectiveDate, 10_000m, TestTime.PaymentRecordedAt)
            .Build();

        var resultCloseContract = loanContract.CloseLoanContract(TestTime.ClosedAt);
   
        Assert.True(resultCloseContract.IsFailed);
        Assert.Equal(PaymentErrors.ExistNotPaidOffPayment.Code,resultCloseContract.Error.Code);
        Assert.Equal(PaymentErrors.ExistNotPaidOffPayment.Type,resultCloseContract.Error.Type);
        Assert.Equal(LoanContractStatus.Active,loanContract.Status);
        Assert.Null(loanContract.CloseDate);
    }
    
    [Fact]
    public void CloseLoanContract_ShouldClose_WhenFullyPaid()
    {
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();      
        var loanContract = LoanContractBuilder
            .FullyPaid(application)
            .Build();
        var resultCloseContract = loanContract.CloseLoanContract(TestTime.ClosedAt);
   
        Assert.True(resultCloseContract.IsSuccess);
        Assert.Equal(LoanContractStatus.Closed,loanContract.Status);
        Assert.Equal(TestTime.ClosedAt,loanContract.CloseDate);
    }
    
    [Fact]
    public void CloseLoanContract_ShouldFail_WhenAlreadyClosed()
    {
        const decimal amount = 100000;
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(amount)
            .Build();      
        var loanContract = LoanContractBuilder
            .Closed(application)
            .Build();

        var againTryCloseContract = loanContract.CloseLoanContract(TestTime.ClosedAt.AddDays(1));
   
        Assert.True(againTryCloseContract.IsFailed);
        Assert.Equal(LoanErrors.LoanContractIsClosed.Code ,againTryCloseContract.Error.Code);
        Assert.Equal(LoanErrors.LoanContractIsClosed.Type ,againTryCloseContract.Error.Type);
        Assert.Equal(LoanContractStatus.Closed,loanContract.Status);
        Assert.Equal(TestTime.ClosedAt,loanContract.CloseDate);
    }
    
    [Fact]
    public void CloseLoanContract_ShouldFail_WhenCloseDateBeforeStartDate()
    {
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();   
        var loanContract = LoanContractBuilder
            .FullyPaid(application)
            .Build();

        var resultCloseContract = loanContract.CloseLoanContract(TestTime.CreatedAt.AddDays(-1));
   
        Assert.True(resultCloseContract.IsFailed);
        Assert.Equal(LoanErrors.LoanContractClosedDateEarlierStartDate.Code ,resultCloseContract.Error.Code);
        Assert.Equal(LoanErrors.LoanContractClosedDateEarlierStartDate.Type ,resultCloseContract.Error.Type);
        Assert.Equal(LoanContractStatus.Active,loanContract.Status);
        Assert.Null(loanContract.CloseDate);

    }
    
    [Fact]
    public void CloseLoanContract_ShouldFail_WhenCloseDateIsDefault()
    {
        DateTimeOffset closedDate = default;
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(12_000m)
            .Build();   
        var loanContract = LoanContractBuilder
            .FullyPaid(application)
            .Build();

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
        const decimal amount = 12_000m;
        const string idempotencyKey = "abc";
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(amount)
            .Build();   
        var loanContract = LoanContractBuilder
            .Active(application)
            .Build();

        var paymentDate = TestDates.ContractStartDate.AddMonths(2);
        var closeDate = TestTime.LoanContractCreated.AddDays(1);

        loanContract.RegisterPayment(paymentDate, amount,TestTime.LoanContractCreated.AddMonths(2),idempotencyKey);

        var result = loanContract.CloseLoanContract(closeDate);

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
    
}