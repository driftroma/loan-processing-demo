namespace LoanProcessing.Bootstrap.Contracts.LoanContracts;

public sealed record PaymentScheduleItemResponse(
    Guid Id,
    Guid LoanContractId,
    int InstallmentNumber,
    DateTime DueDate,
    decimal AmountDue);