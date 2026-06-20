using LoanProcessing.Bootstrap.Contracts.LoanApplications.Enums;

namespace LoanProcessing.Bootstrap.Contracts.LoanApplications;

public sealed record LoanApplicationListItemResponse(
    Guid Id,
    Guid BorrowerId,
    decimal RequestedAmount,
    int TermMonths,
    DateTime CreatedAt,
    LoanApplicationStatusResponse Status);
