using LoanProcessing.Application.LoanContracts.enums;

namespace LoanProcessing.Application.LoanContracts.Dtos;

public sealed record LoanContractDetailDto(
    Guid Id,
    Guid LoanApplicationId,
    Guid BorrowerId,
    decimal Amount,
    int TermMonths,
    DateTime StartDate,
    DateTime? CloseDate,
    LoanContractStatusDto Status,
    IReadOnlyCollection<PaymentScheduleItemDto> PaymentScheduleItems,
    IReadOnlyCollection<PaymentDto> PaymentDetails);

public sealed record PaymentDto(
    Guid Id,
    Guid LoanContractId,
    DateTime PaidAt,
    decimal Amount);

public sealed record PaymentScheduleItemDto(
    Guid Id,
    Guid LoanContractId,
    int InstallmentNumber,
    DateTime DueDate,
    decimal AmountDue);
