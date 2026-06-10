namespace LoanProcessing.Bootstrap.Contracts.LoanApplications;

public record LoanApplicationListItemResponse(
    Guid Id,
    Guid BorrowerId,
    int TermMonths,
    decimal RequestedAmount,
    DateTime CreatedAt,
    DateTime? SubmittedAt,
    DateTime? ApprovedAt,
    DateTime? RejectedAt,
    string? RejectionReason,
    LoanApplicationStatusDtoEnum Status
);

public enum LoanApplicationStatusDtoEnum
{
    Draft,
    Submitted,
    Approved,
    Rejected
}
