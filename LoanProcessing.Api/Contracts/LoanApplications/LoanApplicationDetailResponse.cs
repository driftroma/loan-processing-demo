using LoanProcessing.Api.Contracts.LoanApplications.Enums;

namespace LoanProcessing.Api.Contracts.LoanApplications;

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