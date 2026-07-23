using LoanProcessing.Application.LoanApplications.enums;

namespace LoanProcessing.Application.LoanApplications.Dtos;

public sealed record LoanApplicationListItemDto(
    Guid Id,
    Guid BorrowerId,
    decimal RequestedAmount,
    int TermMonths,
    DateTimeOffset CreatedAt,
    LoanApplicationStatusDto Status);