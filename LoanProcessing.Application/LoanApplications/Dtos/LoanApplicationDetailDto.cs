using LoanProcessing.Application.LoanApplications.Enums;

namespace LoanProcessing.Application.LoanApplications.Dtos;

public sealed record LoanApplicationDetailDto(
    Guid Id,
    Guid BorrowerId,
    int TermMonths,
    decimal RequestedAmount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? SubmittedAt,
    DateTimeOffset? ApprovedAt,
    DateTimeOffset? RejectedAt,
    string? RejectionReason,
    LoanApplicationStatusDto Status,
    long Version);