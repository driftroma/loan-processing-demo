using LoanProcessing.Common;
using LoanProcessing.Domain.Rules;

namespace LoanProcessing.Domain.Applications;

public class LoanApplication
{
    public Guid Id { get;private set; }
    public Guid BorrowerId { get;private set; }
    public int TermMonths { get;private set; }
    public decimal RequestedAmount { get;private set; }
    public DateTime CreatedAt { get; }
    public DateTime? SubmittedAt { get;private set; }
    public DateTime? ApprovedAt { get;private set; }
    public DateTime? RejectedAt { get;private set; } 
    public string? RejectionReason { get;private set; }
    public LoanApplicationStatus Status { get; private set; }
    public bool CanApprove => Status == LoanApplicationStatus.Submitted;
    public bool CanReject => Status == LoanApplicationStatus.Submitted;
    public bool CanSubmit => Status == LoanApplicationStatus.Draft;
    public bool CanCreateContract => Status == LoanApplicationStatus.Approved;
    
    private LoanApplication()
    {
    }
    
    private LoanApplication (
        Guid borrowerId,
        int termMonth,
        decimal requestedAmount,
        DateTime createdAt)
    {
        Id = Guid.NewGuid();
        BorrowerId = borrowerId;
        TermMonths = termMonth;
        RequestedAmount = requestedAmount;
        Status = LoanApplicationStatus.Draft;
        CreatedAt = createdAt;
    }
    

    public static Result<LoanApplication> Create(
        Guid borrowerId,
        int termMonths,
        decimal requestedAmount,
        DateTime createdAt)
    {
        if (borrowerId == Guid.Empty)
        {
            return Result<LoanApplication>.Failed(LoanApplicationErrors.BorrowerIdInvalid);
        }
        if (termMonths < 1)
        {
            return Result<LoanApplication>.Failed(LoanApplicationErrors.TermMonthInvalid);
        }

        if (requestedAmount <= 0)
        {
            return Result<LoanApplication>.Failed(LoanApplicationErrors.RequestedAmountInvalid);
        }
        
        var checkPrecisionResult = MoneyPrecisionRule.EnsureMoneyPrecision(requestedAmount);
        if (checkPrecisionResult.IsFailed)
        {
            return  Result<LoanApplication>.Failed(checkPrecisionResult.Error);
        }
        
        if (createdAt == default)
        {
            return Result<LoanApplication>.Failed(LoanApplicationErrors.CreatedAtEmpty);
        }
        if (createdAt.Kind != DateTimeKind.Utc)
        {
            return Result<LoanApplication>.Failed(LoanApplicationErrors.UtcFormatDateInvalid);
        }
        var application = new LoanApplication(
            borrowerId,
            termMonths,
            requestedAmount,
            createdAt);
        return Result<LoanApplication>.Success(application);
    }

    public Result MarkContractCreated()
    {
        if (Status == LoanApplicationStatus.Approved)
        {
            Status = LoanApplicationStatus.ContractCreated;
            return Result.Success();
        }
        return Result.Failed(LoanApplicationErrors.CanNotCreatedNotApproved);
    }
    public Result Submit(
        DateTime submittedAt)
    {
        if (!CanSubmit)
        {
            return Result.Failed(LoanApplicationErrors.CannotSubmitNotDraft);
        }
        if (submittedAt.Kind != DateTimeKind.Utc)
        {
            return Result.Failed(LoanApplicationErrors.UtcFormatDateInvalid);
        }
        if (submittedAt < CreatedAt )
        {
            return Result.Failed(LoanApplicationErrors.SubmittedAtInvalid);
        }
        Status = LoanApplicationStatus.Submitted;
        SubmittedAt = submittedAt;
        return Result.Success();
    }
    
    public Result Reject(
        DateTime rejectedAt,
        string reason)
    {
        if (!CanReject)
        {
            return Result.Failed(LoanApplicationErrors.CannotRejectNotSubmitted);
        }
        if (string.IsNullOrWhiteSpace(reason))
        {
            return Result.Failed(LoanApplicationErrors.EmptyReasonForRejected);
        }
        if (reason.Length > LoanApplicationLimits.RejectionReasonMaxLength)
        {
            return Result.Failed(LoanApplicationErrors.RejectionReasonTooLong);
        }
        if (SubmittedAt is null)
        {
            return Result.Failed(LoanApplicationErrors.SubmittedAtMissing);
        }
        if (rejectedAt.Kind != DateTimeKind.Utc)
        {
            return Result.Failed(LoanApplicationErrors.UtcFormatDateInvalid);
        }
        if (rejectedAt < SubmittedAt)
        {
            return Result.Failed(LoanApplicationErrors.RejectedAtInvalid);
        }

       
        Status = LoanApplicationStatus.Rejected;
        RejectedAt = rejectedAt;
        RejectionReason = reason;
        return Result.Success();
    }
    
    public Result Approve(
        DateTime approvedAt)
    {
        if (!CanApprove)
        {
            return Result.Failed(LoanApplicationErrors.CannotApproveNotSubmitted);
        }
        if (approvedAt.Kind != DateTimeKind.Utc)
        {
            return Result.Failed(LoanApplicationErrors.UtcFormatDateInvalid);
        }
        if (SubmittedAt is null)
        {
            return Result.Failed(LoanApplicationErrors.SubmittedAtMissing);
        }
        if (approvedAt < SubmittedAt)
        {
            return Result.Failed(LoanApplicationErrors.ApprovedAtInvalid);
        }
        Status = LoanApplicationStatus.Approved;
        ApprovedAt = approvedAt;
        return Result.Success();
    }
}