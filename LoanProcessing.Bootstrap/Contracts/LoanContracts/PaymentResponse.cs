namespace LoanProcessing.Bootstrap.Contracts.LoanContracts;

public sealed record PaymentResponse(
    Guid Id,
    Guid LoanContractId,
    DateTime PaidAt,
    decimal Amount);