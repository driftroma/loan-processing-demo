using LoanProcessing.Common;
using LoanProcessing.Domain.Limits;
using LoanProcessing.Domain.Rules;

namespace LoanProcessing.Domain.Applications;

public class LoanApplication
{
    public Guid Id { get; private set; }
    public Guid BorrowerId { get; private set; }
    public int TermMonths { get; private set; }
    public decimal RequestedAmount { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? SubmittedAt { get; private set; }
    public DateTimeOffset? ApprovedAt { get; private set; }
    public DateTimeOffset? RejectedAt { get; private set; } 
    public string? RejectionReason { get; private set; }
    public LoanApplicationStatus Status { get; private set; }
    public string IdempotencyKey { get; private set; } = null!;
    public long Version { get; private set; }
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
        DateTimeOffset createdAt,
        string idempotencyKey)
    {
        Id = Guid.NewGuid();
        BorrowerId = borrowerId;
        TermMonths = termMonth;
        RequestedAmount = requestedAmount;
        Status = LoanApplicationStatus.Draft;
        CreatedAt = createdAt;
        IdempotencyKey = idempotencyKey;
    }
    
    private void IncrementVersion()
    {
        Version++;
    }
    public static Result<LoanApplication> Create(
        Guid borrowerId,
        int termMonths,
        decimal requestedAmount,
        DateTimeOffset createdAt,
        string idempotencyKey)
    {
        if (borrowerId == Guid.Empty)
        {
            return Result<LoanApplication>.Failed(LoanApplicationErrors.BorrowerIdInvalid);
        }
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return Result<LoanApplication>.Failed(LoanApplicationErrors.IdempotencyKeyEmpty);

        if (idempotencyKey.Length > LoanApplicationLimits.IdempotencyKeyMaxLength)
            return Result<LoanApplication>.Failed(LoanApplicationErrors.IdempotencyKeyTooLong);
        if (termMonths is < LoanApplicationLimits.MinTermMonths or > LoanApplicationLimits.MaxTermMonths)
        {
            return Result<LoanApplication>.Failed(LoanApplicationErrors.TermMonthInvalid);
        }

        if (requestedAmount is < LoanApplicationLimits.MinAmount or > LoanApplicationLimits.MaxAmount)
        {
            return Result<LoanApplication>.Failed(LoanApplicationErrors.RequestedAmountInvalid);
        }
        
        if (requestedAmount < termMonths * 0.01m)
        {
            return Result<LoanApplication>.Failed(LoanErrors.AmountTooSmallForTerm);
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
        
        if (createdAt.Offset != TimeSpan.Zero)
        {
            return Result<LoanApplication>.Failed(
                LoanApplicationErrors.TimestampMustBeUtc);
        }
        
        var application = new LoanApplication(
            borrowerId,
            termMonths,
            requestedAmount,
            createdAt,
            idempotencyKey);
        return Result<LoanApplication>.Success(application);
    }

    public Result MarkContractCreated()
    {
        if (Status == LoanApplicationStatus.Approved)
        {
            Status = LoanApplicationStatus.ContractCreated;
            IncrementVersion();
            return Result.Success();
        }
        return Result.Failed(LoanApplicationErrors.CannotCreateContractNotApproved);
    }
    public Result Submit(
        DateTimeOffset submittedAt)
    {
        if (!CanSubmit)
        {
            return Result.Failed(LoanApplicationErrors.CannotSubmitNotDraft);
        }
        if (submittedAt < CreatedAt )
        {
            return Result.Failed(LoanApplicationErrors.SubmittedAtInvalid);
        }
        
        if (submittedAt.Offset != TimeSpan.Zero)
        {
            return Result.Failed(
                LoanApplicationErrors.TimestampMustBeUtc);
        }
        
        Status = LoanApplicationStatus.Submitted;
        SubmittedAt = submittedAt;
        IncrementVersion();
        return Result.Success();
    }
    
    public Result Reject(
        DateTimeOffset rejectedAt,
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
        if (rejectedAt < SubmittedAt)
        {
            return Result.Failed(LoanApplicationErrors.RejectedAtInvalid);
        }
        
        if (rejectedAt.Offset != TimeSpan.Zero)
        {
            return Result.Failed(
                LoanApplicationErrors.TimestampMustBeUtc);
        }
        
        Status = LoanApplicationStatus.Rejected;
        RejectedAt = rejectedAt;
        RejectionReason = reason;
        IncrementVersion();
        return Result.Success();
    }
    
    public Result Approve(
        DateTimeOffset  approvedAt)
    {
        if (!CanApprove)
        {
            return Result.Failed(LoanApplicationErrors.CannotApproveNotSubmitted);
        }
        if (SubmittedAt is null)
        {
            return Result.Failed(LoanApplicationErrors.SubmittedAtMissing);
        }
        if (approvedAt < SubmittedAt)
        {
            return Result.Failed(LoanApplicationErrors.ApprovedAtInvalid);
        }
        
        if (approvedAt.Offset != TimeSpan.Zero)
        {
            return Result.Failed(
                LoanApplicationErrors.TimestampMustBeUtc);
        }
        
        Status = LoanApplicationStatus.Approved;
        ApprovedAt = approvedAt;
        IncrementVersion();
        return Result.Success();
    }
}