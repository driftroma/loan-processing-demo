using LoanProcessing.Api.Contracts.LoanContracts.Enums;

namespace LoanProcessing.Api.Contracts.LoanContracts;

public sealed record LoanContractDetailResponse(
    Guid Id,
    Guid LoanApplicationId,
    Guid BorrowerId,
    decimal Amount,
    int TermMonths,
    DateOnly StartDate,
    DateTimeOffset? CloseDate,
    LoanContractStatusResponse Status,
    IReadOnlyCollection<PaymentScheduleItemResponse> PaymentScheduleItems,
    IReadOnlyCollection<PaymentResponse> Payments);