using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Bootstrap.Responses;

public sealed record LoanContractDetailResponse(
    Guid Id,
    Guid LoanApplicationId,
    Guid BorrowerId,
    decimal Amount,
    int TermMonths,
    DateTime StartDate,
    DateTime? CloseDate,
    LoanContractStatusDetail Status,
    IReadOnlyCollection<PaymentScheduleItemDetail> PaymentScheduleItems,
    IReadOnlyCollection<PaymentDetail> PaymentDetails);


public sealed record PaymentDetail(
    Guid Id,
    Guid LoanContractId,
    DateTime PaidAt,
    decimal Amount
);

public sealed record PaymentScheduleItemDetail(
    Guid Id,
    Guid LoanContractId,
    int InstallmentNumber,
    DateTime DueDate,
    decimal AmountDue
);

public  enum LoanContractStatusDetail
{
    Active,
    Closed
}
