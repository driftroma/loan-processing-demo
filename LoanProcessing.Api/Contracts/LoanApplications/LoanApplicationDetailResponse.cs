using LoanProcessing.Api.Contracts.LoanApplications.Enums;

namespace LoanProcessing.Api.Contracts.LoanApplications;

public sealed record LoanApplicationDetailResponse(
    Guid Id,
    Guid BorrowerId,
    int TermMonths,
    decimal RequestedAmount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? SubmittedAt,
    DateTimeOffset? ApprovedAt,
    DateTimeOffset? RejectedAt,
    string? RejectionReason,
    LoanApplicationStatusResponse Status,
    long Version);