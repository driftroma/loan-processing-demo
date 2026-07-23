namespace LoanProcessing.Api.Contracts.LoanContracts;

public sealed record PaymentScheduleItemResponse(
    Guid Id,
    Guid LoanContractId,
    int InstallmentNumber,
    DateOnly DueDate,
    decimal AmountDue);