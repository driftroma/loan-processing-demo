using LoanProcessing.Bootstrap.Contracts.LoanApplications.Enums;

namespace LoanProcessing.Bootstrap.Contracts.LoanApplications;

public sealed record LoanApplicationDetailResponse(
    Guid Id,
    Guid BorrowerId,
    int TermMonths,
    decimal RequestedAmount,
    DateTime CreatedAt,
    DateTime? SubmittedAt,
    DateTime? ApprovedAt,
    DateTime? RejectedAt,
    string? RejectionReason,
    LoanApplicationStatusResponse Status);