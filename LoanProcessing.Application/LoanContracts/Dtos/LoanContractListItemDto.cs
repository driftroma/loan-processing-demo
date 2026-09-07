using LoanProcessing.Application.LoanContracts.Enums;

namespace LoanProcessing.Application.LoanContracts.Dtos;

public sealed record LoanContractListItemDto(
    Guid Id,
    Guid LoanApplicationId,
    Guid BorrowerId,
    decimal Amount,
    int TermMonths,
    DateOnly StartDate,
    DateTimeOffset? CloseDate,
    LoanContractStatusDto Status);

