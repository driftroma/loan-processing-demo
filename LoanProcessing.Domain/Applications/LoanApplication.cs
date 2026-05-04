namespace LoanProcessing.Domain.Applications;

public class LoanApplication
{
    public Guid Id { get; }
    public Guid  BorrowerId { get;}
    public int TermMonths { get;}
    public decimal Decimal { get; }
    public DateTime CreatedAt { get; private set; }
    public DateTime SubmittedAt { get;private set; }
    public DateTime ApprovedAt { get;private set; }
    public DateTime RejectedAt { get;private set; }
    public string RejectedReason { get;private set; }
    public LoanApplicationStatus Status { get; private set; }
}