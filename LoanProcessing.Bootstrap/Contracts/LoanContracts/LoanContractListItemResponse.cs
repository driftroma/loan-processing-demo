using LoanProcessing.Bootstrap.Contracts.LoanContracts.Enums;

namespace LoanProcessing.Bootstrap.Contracts.LoanContracts;

public sealed record LoanContractListItemResponse(
    Guid Id,
    Guid LoanApplicationId,
    Guid BorrowerId,
    decimal Amount,
    int TermMonths,
    DateTime StartDate,
    DateTime? CloseDate,
    LoanContractStatusResponse Status);