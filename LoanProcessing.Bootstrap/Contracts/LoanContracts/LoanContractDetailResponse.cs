using LoanProcessing.Bootstrap.Contracts.LoanContracts.Enums;

namespace LoanProcessing.Bootstrap.Contracts.LoanContracts;

public sealed record LoanContractDetailResponse(
    Guid Id,
    Guid LoanApplicationId,
    Guid BorrowerId,
    decimal RequestedAmount,
    int TermMonths,
    DateTime StartDate,
    DateTime? CloseDate,
    LoanContractStatusResponse Status,
    IReadOnlyCollection<PaymentScheduleItemResponse> PaymentScheduleItems,
    IReadOnlyCollection<PaymentResponse> Payments);