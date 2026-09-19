using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Limits;
using LoanProcessing.Testing.Builders;
using LoanProcessing.Testing.Common;

namespace LoanProcessing.Domain.Tests;

public class LoanApplicationTests
{
    static readonly Guid BorrowerId = new Guid("26266E77-4955-4F8C-8CE5-E78CD06BEA62");
    const int TermMonth = 60;
    const decimal RequestAmount = 100_000m;
    const string RejectionReason = "test reason";
    static readonly DateTimeOffset CreatedDate = TestUtils.UtcDate(2000, 2, 1);
    static readonly string  IdempotencyKey = "abc";

    #region Create
     [Fact]
    public void Create_ShouldCreateApplicationWithDraftStatus()
    {
        // 2. Act
        var createResult = LoanApplication.Create(
            borrowerId: Guid.NewGuid(),
            termMonths: 12,
            requestedAmount: 100_000m,
            createdAt: TestTime.LoanContractCreated,
            idempotencyKey: "test-key");
        
        
        // 3. Assert
        Assert.True(createResult.IsSuccess);
        var loanApplication = createResult.Value;
        Assert.Equal(LoanApplicationStatus.Draft,loanApplication.Status);
    }

    [Fact]
    public void Create_ShouldFail_When_borrowerIdIsEmpty()
    {
        // 1. Arrange
        var borrowerId = Guid.Empty;
        
        // 3. Act & Assert
        var createApplicationResult =  LoanApplication.Create(borrowerId,
            TermMonth, 
            RequestAmount,
            CreatedDate,
            IdempotencyKey);
        Assert.True(createApplicationResult.IsFailed);
        Assert.Equal(LoanApplicationErrors.BorrowerIdInvalid.Code, createApplicationResult.Error.Code);
        Assert.Equal(LoanApplicationErrors.BorrowerIdInvalid.Type, createApplicationResult.Error.Type);
        
    }
    
    [Fact]
    public void Create_ShouldFail_WhenRequestedAmountIsZero()
    {
        // 1. Arrange
        var requestAmount = 0;
        
        // 3. Act & Assert
        var createApplicationResult = LoanApplication.Create(BorrowerId,
            TermMonth, 
            requestAmount,
            CreatedDate,
            IdempotencyKey);
        Assert.True(createApplicationResult.IsFailed);
        Assert.Equal(LoanApplicationErrors.RequestedAmountInvalid.Code, createApplicationResult.Error.Code);
        Assert.Equal(LoanApplicationErrors.RequestedAmountInvalid.Type, createApplicationResult.Error.Type);
    }
    
    [Fact]
    public void Create_ShouldFail_WhenRequestedAmountIsNegative()
    {
        // 1. Arrange
        
        var requestAmount = -100;
        
        // 3. Act & Assert
        var createApplicationResult = LoanApplication.Create(BorrowerId,
            TermMonth,
            requestAmount,
            CreatedDate,
            IdempotencyKey);
        Assert.True(createApplicationResult.IsFailed);
        Assert.Equal(LoanApplicationErrors.RequestedAmountInvalid.Code, createApplicationResult.Error.Code);
        Assert.Equal(LoanApplicationErrors.RequestedAmountInvalid.Type, createApplicationResult.Error.Type);
    }
    
    [Fact]
    public void Create_ShouldFail_WhenCreatedDateIsDefault()
    {
        // 1. Arrange
        DateTimeOffset createdDate = default;
        
        // 3. Act & Assert
        var createApplicationResult = LoanApplication.Create(BorrowerId,
            TermMonth,
            RequestAmount,
            createdDate,
            IdempotencyKey);
        Assert.True(createApplicationResult.IsFailed);
        Assert.Equal(LoanApplicationErrors.CreatedAtEmpty.Code, createApplicationResult.Error.Code);
        Assert.Equal(LoanApplicationErrors.CreatedAtEmpty.Type, createApplicationResult.Error.Type);
    }
    
    [Fact]
    public void Create_ShouldFail_WhenTermMonthIsZero()
    {
        // 1. Arrange
        var termMonth = 0;
        
        
        // 3. Act & Assert
        var createApplicationResult = LoanApplication.Create(BorrowerId,
            termMonth,
            RequestAmount,
            CreatedDate,
            IdempotencyKey);
        Assert.True(createApplicationResult.IsFailed);
        Assert.Equal(LoanApplicationErrors.TermMonthInvalid.Code, createApplicationResult.Error.Code);
        Assert.Equal(LoanApplicationErrors.TermMonthInvalid.Type, createApplicationResult.Error.Type);
    }
    
    [Fact]
    public void Create_ShouldFail_WhenTermMonthIsNegative()
    {
        // 1. Arrange
        var termMonth = -1;
        
        
        // 3. Act & Assert
        var createApplicationResult = LoanApplication.Create(BorrowerId,
            termMonth,
            RequestAmount,
            CreatedDate,
            IdempotencyKey);
        Assert.True(createApplicationResult.IsFailed);
        Assert.Equal(LoanApplicationErrors.TermMonthInvalid.Code, createApplicationResult.Error.Code);
        Assert.Equal(LoanApplicationErrors.TermMonthInvalid.Type, createApplicationResult.Error.Type);
    }
    
    [Fact]
    public void Create_WithTooPreciseAmount_ShouldReturnValidationError()
    {
        // arrange
        var createdAt = new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

        // act
        var result = LoanApplication.Create(
            borrowerId: Guid.NewGuid(),
            termMonths: 12,
            requestedAmount: 1000.123m,
            createdAt: createdAt,
            idempotencyKey:"abc");

        // assert
        Assert.True(result.IsFailed);
        Assert.Equal(
            MoneyErrors.PrecisionError.Code,
            result.Error!.Code);
        Assert.Equal(
            MoneyErrors.PrecisionError.Type,
            result.Error.Type);
    }
    
    [Fact]
    public void Create_ShouldFail_WhenTimezoneIsNotZero()
    {
        // 1. Arrange
        var requestAmount = 5000;
        var createdAtTimeZonePlus3 = new DateTimeOffset(
            2026, 1, 1, 10, 0, 0, 
            new TimeSpan(3, 0, 0));
        // 3. Act & Assert
        var createApplicationResult = LoanApplication.Create(BorrowerId,
            TermMonth, 
            requestAmount,
            createdAtTimeZonePlus3,
            IdempotencyKey);
        Assert.True(createApplicationResult.IsFailed);
        Assert.Equal(LoanApplicationErrors.TimestampMustBeUtc.Code, createApplicationResult.Error.Code);
        Assert.Equal(LoanApplicationErrors.TimestampMustBeUtc.Type, createApplicationResult.Error.Type);
    }
    
    [Fact]
    public void Create_ShouldFail_WhenAmountTooSmallForTerm()
    {
        // 60 месяцев × 0.01 = минимум 0.60, а сумма только 0.50
        var result = LoanApplication.Create(
            borrowerId: BorrowerId,
            termMonths: 60,
            requestedAmount: 0.50m,
            createdAt: CreatedDate,
            idempotencyKey: IdempotencyKey);

        Assert.True(result.IsFailed);
        Assert.Equal(LoanErrors.AmountTooSmallForTerm.Code, result.Error.Code);
        Assert.Equal(LoanErrors.AmountTooSmallForTerm.Type, result.Error.Type);
    }

    [Fact]
    public void Create_ShouldSucceed_WhenAmountExactlyMatchesMinimumForTerm()
    {
        // 60 месяцев × 0.01 = ровно 0.60 — граничное значение должно проходить
        var result = LoanApplication.Create(
            borrowerId: BorrowerId,
            termMonths: 60,
            requestedAmount: 0.60m,
            createdAt: CreatedDate,
            idempotencyKey: IdempotencyKey);

        Assert.True(result.IsSuccess);
    }
    

    #endregion

    #region Submit
    [Fact]
    public void Submit_ShouldChangeStatusToSubmitted_WhenApplicationIsDraft()
    {
        // 2. Act
        var loanApplication = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(TestTime.CreatedAt)
            .Build();
        
        var submitResult = loanApplication.Submit(TestTime.SubmittedAt);
        
        // 3. Assert
        Assert.True(submitResult.IsSuccess);
        Assert.Equal(LoanApplicationStatus.Submitted, loanApplication.Status);
    }
    
    [Fact]
    public void Submit_ShouldSetSubmittedAt()
    {
        // 2. Act
        var loanApplication = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(TestTime.CreatedAt)
            .Build();
        var submitResult = loanApplication.Submit(TestTime.SubmittedAt);
        
        // 3. Assert
        Assert.True(submitResult.IsSuccess);
        Assert.Equal(TestTime.SubmittedAt, loanApplication.SubmittedAt);
    }
    
    [Fact]
    public void Submit_ShouldKeepDraftStatus_WhenSubmittedAtEarlierThanCreatedAt()
    {
        // 2. Act
        var loanApplication = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(TestTime.CreatedAt)
            .Build();
        var submitResult = loanApplication.Submit(loanApplication.CreatedAt.AddDays(-1));
        
        // 3. Assert
        Assert.True(submitResult.IsFailed);
        Assert.Equal(LoanApplicationStatus.Draft,loanApplication.Status);
    }
    
    [Fact]
    public void Submit_ShouldFail_WhenApplicationAlreadySubmitted()
    {
        // 2. Act
        var loanApplication = LoanApplicationBuilder
            .Submitted()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .Build();
        
        var submitTwoTimesResult = loanApplication.Submit(TestTime.SubmittedAt);
        
        // 3. Assert
        Assert.True(submitTwoTimesResult.IsFailed);
        Assert.Equal(LoanApplicationErrors.CannotSubmitNotDraft.Code, submitTwoTimesResult.Error.Code);
        Assert.Equal(LoanApplicationErrors.CannotSubmitNotDraft.Type, submitTwoTimesResult.Error.Type);
        Assert.Null(loanApplication.ApprovedAt);
        Assert.Null(loanApplication.RejectedAt);
    }
    
    [Fact]
    public void Submit_ShouldFail_WhenSubmittedAtEarlierCreatedAt()
    {
        // 2. Act
        var loanApplication = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(TestTime.CreatedAt)
            .Build();
        var submitResult = loanApplication.Submit(loanApplication.CreatedAt.AddDays(-1));
        
        // 3. Assert
        Assert.True(submitResult.IsFailed);
        Assert.Equal(LoanApplicationErrors.SubmittedAtInvalid.Code,submitResult.Error.Code);
        Assert.Equal(LoanApplicationErrors.SubmittedAtInvalid.Type,submitResult.Error.Type);
        Assert.Null(loanApplication.SubmittedAt);
        Assert.Null(loanApplication.ApprovedAt);
        Assert.Null(loanApplication.RejectedAt);
    }
    
    [Fact]
    public void Submit_ShouldFail_WhenApplicationIsApproved()
    {
        var loanApplication = LoanApplicationBuilder
            .Approved()
            .Build();

        var result = loanApplication.Submit(TestTime.ApprovedAt);
        Assert.True(result.IsFailed);
        Assert.Equal(LoanApplicationErrors.CannotSubmitNotDraft.Code, result.Error.Code);
        Assert.Equal(LoanApplicationErrors.CannotSubmitNotDraft.Type, result.Error.Type);
        Assert.NotNull(loanApplication.SubmittedAt);
        Assert.NotNull(loanApplication.ApprovedAt);
        Assert.Null(loanApplication.RejectedAt);
    }
    
    [Fact]
    public void Submit_ShouldFail_WhenApplicationIsSubmitted()
    {
        var loanApplication = LoanApplicationBuilder
            .Submitted()
            .Build();

        var result = loanApplication.Submit(TestTime.SubmittedAt);
        Assert.True(result.IsFailed);
        Assert.Equal(LoanApplicationErrors.CannotSubmitNotDraft.Code, result.Error.Code);
        Assert.Equal(LoanApplicationErrors.CannotSubmitNotDraft.Type, result.Error.Type);
        Assert.NotNull(loanApplication.SubmittedAt);
        Assert.Null(loanApplication.ApprovedAt);
        Assert.Null(loanApplication.RejectedAt);
    }
    
  
    

    #endregion
    
    #region Approve
    [Fact]
    public void Approve_ShouldChangeStatusToApproved_WhenApplicationIsSubmitted()
    {
        // 2. Act
        var loanApplication = LoanApplicationBuilder
            .Submitted()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .Build();
        var approvedResult = loanApplication.Approve(TestTime.SubmittedAt);
        
        // 3. Assert
        Assert.True(approvedResult.IsSuccess);
        Assert.Equal(LoanApplicationStatus.Approved, loanApplication.Status);
        Assert.Null(loanApplication.RejectedAt);
    }
    
    [Fact]
    public void Approve_ShouldSetApprovedAt()
    {
        // 2. Act
        var loanApplication = LoanApplicationBuilder
            .Submitted()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .Build();

        var approvedResult = loanApplication.Approve(TestTime.ApprovedAt);
        
        
        // 3. Assert
        Assert.True(approvedResult.IsSuccess);
        Assert.Equal(TestTime.ApprovedAt, loanApplication.ApprovedAt);
    }
    
    [Fact]
    public void Approve_ShouldFail_WhenTimeIsNotUtc()
    {
        // 1. Arrange
        var createdAtTimeZonePlus3 = new DateTimeOffset(
            2026, 1, 2, 18, 0, 0, 
            new TimeSpan(3, 0, 0));
        // 2. Act
        var loanApplication = LoanApplicationBuilder
            .Submitted()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .Build();

        var approvedResult = loanApplication.Approve(createdAtTimeZonePlus3);
        
        
        // 3. Assert
        Assert.True(approvedResult.IsFailed);
        Assert.Equal(LoanApplicationErrors.TimestampMustBeUtc.Code, approvedResult.Error.Code);
        Assert.Equal(LoanApplicationErrors.TimestampMustBeUtc.Type, approvedResult.Error.Type);
    }
    
    [Fact]
    public void Approve_ShouldFail_WhenApplicationIsDraft()
    {
        // 2. Act
        var loanApplication = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(TestTime.CreatedAt)
            .Build();
        var approveResult = loanApplication.Approve(TestTime.ApprovedAt);
        
        // 3. Assert
        Assert.True(approveResult.IsFailed);
        Assert.Equal(LoanApplicationErrors.CannotApproveNotSubmitted.Code,approveResult.Error.Code);
        Assert.Equal(LoanApplicationErrors.CannotApproveNotSubmitted.Type,approveResult.Error.Type);
        Assert.Null(loanApplication.ApprovedAt);
        Assert.Null(loanApplication.RejectedAt);
    }

    [Fact]
    public void Approve_ShouldFail_WhenApplicationIsRejected()
    {
        var loanApplication = LoanApplicationBuilder
            .Rejected()
            .Build();

        var result = loanApplication.Approve(TestTime.ApprovedAt);
        Assert.True(result.IsFailed);
        Assert.Equal(LoanApplicationErrors.CannotApproveNotSubmitted.Code,result.Error.Code);
        Assert.Equal(LoanApplicationErrors.CannotApproveNotSubmitted.Type,result.Error.Type);
        Assert.Null(loanApplication.ApprovedAt);
        Assert.NotNull(loanApplication.RejectedAt);
        
    }
    
    [Fact]
    public void Approve_ShouldFail_WhenApplicationIsApproved()
    {
        var loanApplication = LoanApplicationBuilder
            .Approved()
            .Build();

        var result = loanApplication.Approve(TestTime.ApprovedAt);
        Assert.True(result.IsFailed);
        Assert.Equal(LoanApplicationErrors.CannotApproveNotSubmitted.Code,result.Error.Code);
        Assert.Equal(LoanApplicationErrors.CannotApproveNotSubmitted.Type,result.Error.Type);
        Assert.NotNull(loanApplication.ApprovedAt);
        Assert.Null(loanApplication.RejectedAt);
        
    }
    
    
    [Fact]
    public void Approve_ShouldFail_WhenApproveDateEarlySubmittedDate()
    {
        // 2. Act
        var loanApplication = LoanApplicationBuilder
            .Submitted()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .Build();
        var approvedResult = loanApplication.Approve(TestTime.SubmittedAt.AddDays(-1));
        
        // 3. Assert
        Assert.True(approvedResult.IsFailed);
        Assert.Equal(LoanApplicationErrors.ApprovedAtInvalid.Code,approvedResult.Error.Code);
        Assert.Equal(LoanApplicationErrors.ApprovedAtInvalid.Type,approvedResult.Error.Type);
        Assert.Null(loanApplication.ApprovedAt);
        Assert.Null(loanApplication.RejectedAt);
    }
    #endregion

    #region Reject
    [Fact]
    public void Rejected_ShouldChangeStatusToRejected_WhenApplicationIsSubmitted()
    {
        // 2. Act
        var loanApplication = LoanApplicationBuilder
            .Submitted()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .Build();

        var rejectResult = loanApplication.Reject(TestTime.RejectedAt,RejectionReason);
        
        // 3. Assert
        Assert.True(rejectResult.IsSuccess);
        Assert.Equal(LoanApplicationStatus.Rejected,loanApplication.Status);
    }
    
    [Fact]
    public void Reject_ShouldSetRejectedAtAndReason()
    {
        // 2. Act
        var loanApplication = LoanApplicationBuilder
            .Submitted()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .Build();

        var rejectResult = loanApplication.Reject(TestTime.RejectedAt,RejectionReason);
        
        // 3. Assert
        Assert.True(rejectResult.IsSuccess);
        Assert.Equal(TestTime.RejectedAt,loanApplication.RejectedAt);
        Assert.Equal(RejectionReason,loanApplication.RejectionReason);
    }
    [Fact]
    public void Reject_ShouldFail_WhenApplicationIsDraft()
    {
        // 2. Act
        var loanApplication = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(TestTime.CreatedAt)
            .Build();
        var rejectResult = loanApplication.Reject(TestTime.RejectedAt,RejectionReason);
        
        // 3. Assert
        Assert.True(rejectResult.IsFailed);
        Assert.Equal(LoanApplicationErrors.CannotRejectNotSubmitted.Code,rejectResult.Error.Code);
        Assert.Equal(LoanApplicationErrors.CannotRejectNotSubmitted.Type,rejectResult.Error.Type);
        Assert.Null(loanApplication.RejectedAt);
        Assert.Null(loanApplication.SubmittedAt);
        Assert.Null(loanApplication.ApprovedAt);
    }
    
    [Fact]
    public void Reject_ShouldFail_WhenReasonIsEmpty()
    {
        // 1. Arrange
        const string rejectReason = "";
        
        // 2. Act
        var loanApplication = LoanApplicationBuilder
            .Submitted()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .Build();

        var rejectResult = loanApplication.Reject(TestTime.RejectedAt,rejectReason);
        
        // 3. Assert
        Assert.True(rejectResult.IsFailed);
        Assert.Equal(LoanApplicationErrors.EmptyReasonForRejected.Code,rejectResult.Error.Code);
        Assert.Equal(LoanApplicationErrors.EmptyReasonForRejected.Type,rejectResult.Error.Type);
        Assert.Null(loanApplication.RejectedAt);
        Assert.Null(loanApplication.ApprovedAt);
    }
    
    [Fact]
    public void Reject_ShouldFail_WhenRejectedAtEarlierSubmittedAt()
    {
        // 2. Act
        var loanApplication = LoanApplicationBuilder
            .Submitted()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .Build();

        var rejectResult = loanApplication.Reject(TestTime.SubmittedAt.AddDays(-1),RejectionReason);
        
        // 3. Assert
        Assert.True(rejectResult.IsFailed);
        Assert.Equal(LoanApplicationErrors.RejectedAtInvalid.Code,rejectResult.Error.Code);
        Assert.Equal(LoanApplicationErrors.RejectedAtInvalid.Type,rejectResult.Error.Type);
        Assert.Null(loanApplication.RejectedAt);
    }
    
    [Fact]
    public void RejectedApplication_ShouldNotBeApproved()
    {
        var application = LoanApplicationBuilder
            .Rejected()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithRejectedAt(TestTime.RejectedAt)
            .WithRejectionReason("reason")
            .Build();

        var result = application.Approve(
            TestTime.RejectedAt.AddHours(1));

        Assert.True(result.IsFailed);
        Assert.Equal(
            LoanApplicationErrors.CannotApproveNotSubmitted.Code,
            result.Error!.Code);

        Assert.Equal(
            LoanApplicationStatus.Rejected,
            application.Status);

        Assert.Null(application.ApprovedAt);
    }
    
    [Fact]
    public void Reject_ShouldKeepSubmittedStatus_WhenReasonIsEmpty()
    {
        var loanApplication = LoanApplicationBuilder
            .Submitted()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .Build();
        
        var rejectResult = loanApplication.Reject(TestTime.RejectedAt, "");

        Assert.True(rejectResult.IsFailed);
        Assert.Equal(LoanApplicationStatus.Submitted, loanApplication.Status);
        Assert.Null(loanApplication.RejectedAt);
        Assert.Null(loanApplication.RejectionReason);
    }
    
    [Fact]
    public void RejectApplication_WithTooLongReason_ShouldReturnValidationError()
    {
        // arrange
        var application = LoanApplicationBuilder
            .Submitted()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .Build();

        
        var tooLongReason = new string(
            'x',
            LoanApplicationLimits.RejectionReasonMaxLength + 1);

        // act
        var result = application.Reject(
            TestTime.RejectedAt,
            tooLongReason);

        // assert
        Assert.True(result.IsFailed);
        Assert.Equal(
            LoanApplicationErrors.RejectionReasonTooLong.Code,
            result.Error!.Code);
        Assert.Equal(
            LoanApplicationErrors.RejectionReasonTooLong.Type,
            result.Error.Type);

        Assert.Equal(LoanApplicationStatus.Submitted, application.Status);
        Assert.Null(application.RejectedAt);
        Assert.Null(application.RejectionReason);
    }
    
    #endregion
    
    #region Contract Creation Logic

    
    [Fact]
    public void Create_ShouldBeFalse_WhenApplicationIsDraft()
    {
        // 2. Act
        var loanApplication = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(TestTime.CreatedAt)
            .Build();
        
        // 3. Assert
        Assert.False(loanApplication.CanCreateContract);
    }
    
    [Fact]
    public void Create_ShouldBeTrue_WhenApplicationIsApproved()
    {
        // 2. Act
        var loanApplication = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();
        
        // 3. Assert

        Assert.True(loanApplication.CanCreateContract);
    }
    
    [Fact]
    public void MarkContractCreated_ShouldChangeStatus_WhenApplicationIsApproved()
    {
        // Arrange
        var application = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();

        // Act
        var result = application.MarkContractCreated();

        // Assert
        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(LoanApplicationStatus.ContractCreated, application.Status);
    }
    
    [Fact]
    public void MarkContractCreated_ShouldFail_WhenApplicationIsDraft()
    {
        // Arrange
        var application = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(TestTime.CreatedAt)
            .Build();

        // Act
        var result = application.MarkContractCreated();

        // Assert
        Assert.True(result.IsFailed);
        Assert.Equal(
            LoanApplicationErrors.CannotCreateContractNotApproved.Code,
            result.Error!.Code);

        Assert.Equal(LoanApplicationStatus.Draft, application.Status);
    }
    
    [Fact]
    public void MarkContractCreated_ShouldFail_WhenApplicationIsSubmitted()
    {
        // Arrange
        var application = LoanApplicationBuilder
            .Submitted()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .Build();

        // Act
        var result = application.MarkContractCreated();

        // Assert
        Assert.True(result.IsFailed);
        Assert.Equal(
            LoanApplicationErrors.CannotCreateContractNotApproved.Code,
            result.Error!.Code);

        Assert.Equal(LoanApplicationStatus.Submitted, application.Status);
    }

    [Fact]
    public void MarkContractCreated_ShouldFail_WhenApplicationIsRejected()
    {
        // Arrange
        var application = LoanApplicationBuilder
            .Rejected()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithRejectedAt(TestTime.RejectedAt)
            .WithRejectionReason("test reason")
            .Build();

        
        // Act
        var result = application.MarkContractCreated();

        // Assert
        Assert.True(result.IsFailed);
        Assert.Equal(
            LoanApplicationErrors.CannotCreateContractNotApproved.Code,
            result.Error!.Code);

        Assert.Equal(LoanApplicationStatus.Rejected, application.Status);
    }
    
    #endregion
    
}