using Scoring.Common;

namespace LoanProcessing.Domain.Applications;

public class LoanApplication
{
    public Guid Id { get; }
    public Guid  BorrowerId { get;}
    public int TermMonths { get;}
    public decimal RequestedAmount { get; }
    public DateTime CreatedAt { get; private set; }
    public DateTime SubmittedAt { get;private set; }
    public DateTime ApprovedAt { get;private set; }
    public DateTime RejectedAt { get;private set; } 
    public string RejectedReason { get;private set; }
    public LoanApplicationStatus Status { get; private set; }
    public bool CanApproved => Status == LoanApplicationStatus.Submitted;
    public bool CanRejected => Status == LoanApplicationStatus.Submitted;
    public bool CanSubmitted => Status == LoanApplicationStatus.Draft;
    public bool CanCreateLoan => Status == LoanApplicationStatus.Approved;

    private LoanApplication()
    {}
    
    private LoanApplication (Guid borrowerId, int termMonth, decimal requestedAmount, DateTime createdAt)
    {
        if (borrowerId == Guid.Empty)
        {
            throw new ArgumentException(Messages.BorrowerIdInvalid);
        }

        if (termMonth < 1)
        {
            throw new ArgumentException(Messages.MonthCountInvalid);
        }

        if (requestedAmount <= 0)
        {
            throw new ArgumentException(Messages.RequestedAmountInvalid);
        }
        Id = Guid.NewGuid();
        BorrowerId = borrowerId;
        TermMonths = termMonth;
        RequestedAmount = requestedAmount;
        Status = LoanApplicationStatus.Draft;
        CreatedAt = createdAt;
        RejectedReason = string.Empty;
    }
    

    public static LoanApplication Create(Guid borrowerId, int termMonth, decimal requestedAmount,DateTime createdAt)
    {
        return new LoanApplication(borrowerId,termMonth,requestedAmount,createdAt);
    }
    
    public Result Submitted(DateTime submittedAt)
    {
        if (!CanSubmitted)
        {
            return Result.Failed(Messages.NotSubmitted);
        }
        Status = LoanApplicationStatus.Submitted;
        SubmittedAt = submittedAt;
        return Result.Success;
    }
    
    public Result Rejected(DateTime rejectedAt,string reason)
    {
        if (!CanRejected)
        {
            return Result.Failed(Messages.NotRejected);
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return Result.Failed(Messages.EmptyReasonForRejected);
        }
        Status = LoanApplicationStatus.Rejected;
        RejectedAt = rejectedAt;
        return Result.Success;
    }
    
    public Result Approved(DateTime approvedAt)
    {
        if (!CanApproved)
        {
            return Result.Failed(Messages.NotApproved);
        }
        Status = LoanApplicationStatus.Approved;
        return Result.Success;
    }
}