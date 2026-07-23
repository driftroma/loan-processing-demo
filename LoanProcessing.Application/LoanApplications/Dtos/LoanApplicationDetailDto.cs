using LoanProcessing.Application.LoanApplications.enums;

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
    LoanApplicationStatusDto Status);