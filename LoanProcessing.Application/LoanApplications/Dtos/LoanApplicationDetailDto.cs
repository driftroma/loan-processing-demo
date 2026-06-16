using LoanProcessing.Application.LoanApplications.enums;

namespace LoanProcessing.Application.LoanApplications.Dtos;

public sealed record LoanApplicationDetailDto(
    Guid Id,
    Guid BorrowerId,
    int TermMonths,
    decimal RequestedAmount,
    DateTime CreatedAt,
    DateTime? SubmittedAt,
    DateTime? ApprovedAt,
    DateTime? RejectedAt,
    string? RejectionReason,
    LoanApplicationStatusDto Status);