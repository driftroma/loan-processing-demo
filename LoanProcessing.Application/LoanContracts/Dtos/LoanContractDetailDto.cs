using LoanProcessing.Application.LoanContracts.Enums;

namespace LoanProcessing.Application.LoanContracts.Dtos;

public sealed record LoanContractDetailDto(
    Guid Id,
    Guid LoanApplicationId,
    Guid BorrowerId,
    decimal Amount,
    int TermMonths,
    DateOnly StartDate,
    DateTimeOffset? CloseDate,
    LoanContractStatusDto Status,
    IReadOnlyCollection<PaymentScheduleItemDto> PaymentScheduleItems,
    IReadOnlyCollection<PaymentDto> PaymentDetails);

public sealed record PaymentDto(
    Guid Id,
    Guid LoanContractId,
    DateOnly EffectiveDate,
    decimal Amount,
    DateTimeOffset RecordedAt);

public sealed record PaymentScheduleItemDto(
    Guid Id,
    Guid LoanContractId,
    int InstallmentNumber,
    DateOnly DueDate,
    decimal AmountDue);
