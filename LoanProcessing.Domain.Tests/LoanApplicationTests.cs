using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Domain.Tests;

public class LoanApplicationTests
{
    static readonly Guid BorrowerId = new Guid("26266E77-4955-4F8C-8CE5-E78CD06BEA62");
    const int TermMonth = 60;
    const decimal RequestAmount = 100_000m;
    const string RejectionReason = "test reason";
    static readonly DateTimeOffset CreatedDate = TestUtils.UtcDate(2000, 2, 1);
    static readonly DateTimeOffset SubmittedDate = TestUtils.UtcDate(2000, 2, 2);
    static readonly DateTimeOffset RejectedDate = TestUtils.UtcDate(2000, 2, 3);
    static readonly DateTimeOffset ApprovedDate = TestUtils.UtcDate(2000, 2, 3);
    static readonly string  IdempotencyKey = "abc";

    #region Create
     [Fact]
    public void Create_ShouldCreateApplicationWithDraftStatus()
    {
        // 2. Act
        var loanApplication = GenerateDraftLoanApplication();
        
        // 3. Assert
        Assert.Equal(LoanApplicationStatus.Draft,loanApplication.Status);
    }

    [Fact]
    public void Create_ShouldFail_When_borrowerIdIsEmpty()
    {
        // 1. Arrange
        var borrowerId = Guid.Empty;
        
        // 3. Act & Assert
        var createApplicationResult =  LoanApplication.Create(borrowerId,TermMonth, RequestAmount,CreatedDate,IdempotencyKey);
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
        var createApplicationResult = LoanApplication.Create(BorrowerId,TermMonth,requestAmount,CreatedDate,IdempotencyKey);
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
        var createApplicationResult = LoanApplication.Create(BorrowerId,TermMonth,requestAmount,CreatedDate,IdempotencyKey);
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
        var createApplicationResult = LoanApplication.Create(BorrowerId,TermMonth,RequestAmount,createdDate,IdempotencyKey);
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
        var createApplicationResult = LoanApplication.Create(BorrowerId,termMonth,RequestAmount,CreatedDate,IdempotencyKey);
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
        var createApplicationResult = LoanApplication.Create(BorrowerId,termMonth,RequestAmount,CreatedDate,IdempotencyKey);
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
    

    #endregion

    #region Submit
    [Fact]
    public void Submit_ShouldChangeStatusToSubmitted_WhenApplicationIsDraft()
    {
        // 2. Act
        var loanApplication = GenerateDraftLoanApplication();
        var submitResult = loanApplication.Submit(SubmittedDate);
        
        // 3. Assert
        Assert.True(submitResult.IsSuccess);
        Assert.Equal(LoanApplicationStatus.Submitted, loanApplication.Status);
    }
    
    [Fact]
    public void Submit_ShouldSetSubmittedAt()
    {
        // 2. Act
        var loanApplication = GenerateDraftLoanApplication();
        var submitResult = loanApplication.Submit(SubmittedDate);
        
        // 3. Assert
        Assert.True(submitResult.IsSuccess);
        Assert.Equal(SubmittedDate, loanApplication.SubmittedAt);
    }
    
    [Fact]
    public void Submit_ShouldKeepDraftStatus_WhenSubmittedAtEarlierThanCreatedAt()
    {
        // 2. Act
        var loanApplication = GenerateDraftLoanApplication();
        var submitResult = loanApplication.Submit(CreatedDate.AddDays(-1));
        
        // 3. Assert
        Assert.True(submitResult.IsFailed);
        Assert.Equal(LoanApplicationStatus.Draft,loanApplication.Status);
    }
    
    [Fact]
    public void Submit_ShouldFail_WhenApplicationAlreadySubmitted()
    {
        // 2. Act
        var loanApplication = GenerateDraftLoanApplication();
        loanApplication.Submit(SubmittedDate);
        var submitTwoTimesResult = loanApplication.Submit(SubmittedDate);
        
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
        // 1. Arrange
      
        var submittedDate = TestUtils.UtcDate(2000, 1, 1);
        
        // 2. Act
        var loanApplication = GenerateDraftLoanApplication();
        var submitResult = loanApplication.Submit(submittedDate);
        
        // 3. Assert
        Assert.True(submitResult.IsFailed);
        Assert.Equal(LoanApplicationErrors.SubmittedAtInvalid.Code,submitResult.Error.Code);
        Assert.Equal(LoanApplicationErrors.SubmittedAtInvalid.Type,submitResult.Error.Type);
        Assert.Null(loanApplication.SubmittedAt);
        Assert.Null(loanApplication.ApprovedAt);
        Assert.Null(loanApplication.RejectedAt);
    }
    
    [Fact]
    public void Approve_ShouldChangeStatusToApproved_WhenApplicationIsSubmitted()
    {
        // 2. Act
        var loanApplication = GenerateDraftLoanApplication();
        loanApplication.Submit(SubmittedDate);
        var approvedResult = loanApplication.Approve(ApprovedDate);
        
        
        // 3. Assert
        Assert.True(approvedResult.IsSuccess);
        Assert.Equal(LoanApplicationStatus.Approved, loanApplication.Status);
        Assert.Null(loanApplication.RejectedAt);
    }
    

    #endregion
    
    #region Approve
    [Fact]
    public void Approve_ShouldSetApprovedAt()
    {
        // 2. Act
        var loanApplication = GenerateDraftLoanApplication();
        loanApplication.Submit(SubmittedDate);
        var approvedResult = loanApplication.Approve(ApprovedDate);
        
        
        // 3. Assert
        Assert.True(approvedResult.IsSuccess);
        Assert.Equal(ApprovedDate, loanApplication.ApprovedAt);
    }
    
    [Fact]
    public void Approve_ShouldFail_WhenApplicationIsDraft()
    {
        // 2. Act
        var loanApplication = GenerateDraftLoanApplication();
        var approveResult = loanApplication.Approve(ApprovedDate);
        
        
        // 3. Assert
        Assert.True(approveResult.IsFailed);
        Assert.Equal(LoanApplicationErrors.CannotApproveNotSubmitted.Code,approveResult.Error.Code);
        Assert.Equal(LoanApplicationErrors.CannotApproveNotSubmitted.Type,approveResult.Error.Type);
        Assert.Null(loanApplication.ApprovedAt);
        Assert.Null(loanApplication.RejectedAt);
    }
    
    [Fact]
    public void Approve_ShouldFail_WhenApproveDateEarlySubmittedDate()
    {
        // 1. Arrange
       
        var approvedDate = TestUtils.UtcDate(2000, 2, 1);
        
        // 2. Act
        var loanApplication = GenerateDraftLoanApplication();
        loanApplication.Submit(SubmittedDate);
        var approvedResult = loanApplication.Approve(approvedDate);
        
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
        var loanApplication = GenerateDraftLoanApplication();
        loanApplication.Submit(SubmittedDate);
        var rejectResult = loanApplication.Reject(RejectedDate,RejectionReason);
        
        // 3. Assert
        Assert.True(rejectResult.IsSuccess);
        Assert.Equal(LoanApplicationStatus.Rejected,loanApplication.Status);
    }
    
    [Fact]
    public void Reject_ShouldSetRejectedAtAndReason()
    {
        // 2. Act
        var loanApplication = GenerateDraftLoanApplication();
        loanApplication.Submit(SubmittedDate);
        var rejectResult = loanApplication.Reject(RejectedDate,RejectionReason);
        
        // 3. Assert
        Assert.True(rejectResult.IsSuccess);
        Assert.Equal(RejectedDate,loanApplication.RejectedAt);
        Assert.Equal(RejectionReason,loanApplication.RejectionReason);
    }
    [Fact]
    public void Reject_ShouldFail_WhenApplicationIsDraft()
    {
        // 2. Act
        var loanApplication = GenerateDraftLoanApplication();
        var rejectResult = loanApplication.Reject(RejectedDate,RejectionReason);
        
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
        var loanApplication = GenerateDraftLoanApplication();
        loanApplication.Submit(SubmittedDate);
        var rejectResult = loanApplication.Reject(RejectedDate,rejectReason);
        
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
        // 1. Arrange
      
        var rejectDate = TestUtils.UtcDate(2000, 2, 1);
        
        // 2. Act
        var loanApplication = GenerateDraftLoanApplication();
        loanApplication.Submit(SubmittedDate);
        var rejectResult = loanApplication.Reject(rejectDate,RejectionReason);
        
        // 3. Assert
        Assert.True(rejectResult.IsFailed);
        Assert.Equal(LoanApplicationErrors.RejectedAtInvalid.Code,rejectResult.Error.Code);
        Assert.Equal(LoanApplicationErrors.RejectedAtInvalid.Type,rejectResult.Error.Type);
        Assert.Null(loanApplication.RejectedAt);
    }
    
    [Fact]
    public void RejectedApplication_ShouldNotBeApproved()
    {
        // 2. Act
        var loanApplication = GenerateDraftLoanApplication();
        loanApplication.Submit(SubmittedDate);
        var rejectResult = loanApplication.Reject(RejectedDate,RejectionReason);
        var approveResult = loanApplication.Approve(ApprovedDate);
        
        // 3. Assert
        Assert.True(rejectResult.IsSuccess);
        Assert.True(approveResult.IsFailed);
        Assert.Equal(LoanApplicationErrors.CannotApproveNotSubmitted.Code, approveResult.Error.Code);
        Assert.Equal(LoanApplicationErrors.CannotApproveNotSubmitted.Type, approveResult.Error.Type);
    }
    
    [Fact]
    public void Reject_ShouldKeepSubmittedStatus_WhenReasonIsEmpty()
    {
        var loanApplication = GenerateDraftLoanApplication();
        loanApplication.Submit(SubmittedDate);

        var rejectResult = loanApplication.Reject(RejectedDate, "");

        Assert.True(rejectResult.IsFailed);
        Assert.Equal(LoanApplicationStatus.Submitted, loanApplication.Status);
        Assert.Null(loanApplication.RejectedAt);
        Assert.Null(loanApplication.RejectionReason);
    }
    
    [Fact]
    public void RejectApplication_WithTooLongReason_ShouldReturnValidationError()
    {
        // arrange
        var application = CreateSubmittedLoanApplication();

        var rejectedAt = application.SubmittedAt!.Value.AddDays(1);

        var tooLongReason = new string(
            'x',
            LoanApplicationLimits.RejectionReasonMaxLength + 1);

        // act
        var result = application.Reject(
            rejectedAt,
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
    
    [Fact]
    public void ApprovedApplication_ShouldNotBeRejected()
    {
        // 2. Act
        var loanApplication = GenerateDraftLoanApplication();
        loanApplication.Submit(SubmittedDate);
        loanApplication.Approve(ApprovedDate);
        var rejectResult = loanApplication.Reject(RejectedDate,RejectionReason);
        
        
        // 3. Assert
        Assert.True(rejectResult.IsFailed);
        Assert.Equal(LoanApplicationErrors.CannotRejectNotSubmitted.Code, rejectResult.Error.Code);
        Assert.Equal(LoanApplicationErrors.CannotRejectNotSubmitted.Type, rejectResult.Error.Type);
    }
    

    #endregion
    
    #region Contract Creation Logic

    
    [Fact]
    public void Create_ShouldBeFalse_WhenApplicationIsDraft()
    {
        // 2. Act
        var loanApplication = GenerateDraftLoanApplication();
        
        // 3. Assert
        Assert.False(loanApplication.CanCreateContract);
    }
    
    [Fact]
    public void Create_ShouldBeTrue_WhenApplicationIsApproved()
    {
        // 2. Act
        var loanApplication = GenerateDraftLoanApplication();
        loanApplication.Submit(SubmittedDate);
        var approvedResult = loanApplication.Approve(ApprovedDate);
        
        // 3. Assert
        Assert.True(approvedResult.IsSuccess);
        Assert.True(loanApplication.CanCreateContract);
    }
    
    [Fact]
    public void MarkContractCreated_ShouldChangeStatus_WhenApplicationIsApproved()
    {
        // Arrange
        var application = GenerateDraftLoanApplication();

        var submitResult = application.Submit(SubmittedDate);
        Assert.True(submitResult.IsSuccess, submitResult.Message);

        var approveResult = application.Approve(ApprovedDate);
        Assert.True(approveResult.IsSuccess, approveResult.Message);

        // Act
        var result = application.MarkContractCreated();

        // Assert
        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(LoanApplicationStatus.ContractCreated, application.Status);
    }
    
    [Fact]
    public void MarkContractCreated_ShouldFail_WhenApplicationIsDraft()
    {
        // Arrange
        var application = GenerateDraftLoanApplication();

        // Act
        var result = application.MarkContractCreated();

        // Assert
        Assert.True(result.IsFailed);
        Assert.Equal(
            LoanApplicationErrors.CanNotCreatedNotApproved.Code,
            result.Error!.Code);

        Assert.Equal(LoanApplicationStatus.Draft, application.Status);
    }
    
    [Fact]
    public void MarkContractCreated_ShouldFail_WhenApplicationIsSubmitted()
    {
        // Arrange
        var application = GenerateDraftLoanApplication();

        var submitResult = application.Submit(SubmittedDate);
        Assert.True(submitResult.IsSuccess, submitResult.Message);

        // Act
        var result = application.MarkContractCreated();

        // Assert
        Assert.True(result.IsFailed);
        Assert.Equal(
            LoanApplicationErrors.CanNotCreatedNotApproved.Code,
            result.Error!.Code);

        Assert.Equal(LoanApplicationStatus.Submitted, application.Status);
    }

    [Fact]
    public void MarkContractCreated_ShouldFail_WhenApplicationIsRejected()
    {
        // Arrange
        var application = GenerateDraftLoanApplication();

        var submitResult = application.Submit(SubmittedDate);
        Assert.True(submitResult.IsSuccess, submitResult.Message);

        var rejectResult = application.Reject(RejectedDate, RejectionReason);
        Assert.True(rejectResult.IsSuccess, rejectResult.Message);

        // Act
        var result = application.MarkContractCreated();

        // Assert
        Assert.True(result.IsFailed);
        Assert.Equal(
            LoanApplicationErrors.CanNotCreatedNotApproved.Code,
            result.Error!.Code);

        Assert.Equal(LoanApplicationStatus.Rejected, application.Status);
    }
    
    #endregion

    #region Private

    private static LoanApplication GenerateDraftLoanApplication()
    {
        var result = LoanApplication.Create(BorrowerId,TermMonth,RequestAmount,CreatedDate,IdempotencyKey);
        Assert.True(result.IsSuccess);
        return result.Value!;
    }
    
    private static LoanApplication CreateSubmittedLoanApplication()
    {
        var createdAt = new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);
        var submittedAt = createdAt.AddDays(1);

        var createResult = LoanApplication.Create(
            borrowerId: Guid.NewGuid(),
            termMonths: 12,
            requestedAmount: 100_000m,
            createdAt: createdAt,
            idempotencyKey:"abc");

        Assert.True(createResult.IsSuccess);

        var application = createResult.Value!;

        var submitResult = application.Submit(submittedAt);

        Assert.True(submitResult.IsSuccess);

        return application;
    }

    #endregion
    
}