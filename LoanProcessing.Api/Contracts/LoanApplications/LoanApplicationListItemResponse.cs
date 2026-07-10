using LoanProcessing.Api.Contracts.LoanApplications.Enums;

namespace LoanProcessing.Api.Contracts.LoanApplications;

public sealed record LoanApplicationListItemResponse(
    Guid Id,
    Guid BorrowerId,
    decimal RequestedAmount,
    int TermMonths,
    DateTime CreatedAt,
    LoanApplicationStatusResponse Status);
