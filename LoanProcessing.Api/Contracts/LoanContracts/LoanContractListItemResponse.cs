using LoanProcessing.Api.Contracts.LoanContracts.Enums;

namespace LoanProcessing.Api.Contracts.LoanContracts;

public sealed record LoanContractListItemResponse(
    Guid Id,
    Guid LoanApplicationId,
    Guid BorrowerId,
    decimal RequestedAmount,
    int TermMonths,
    DateOnly StartDate,
    DateTimeOffset? CloseDate,
    LoanContractStatusResponse Status);