namespace LoanProcessing.Bootstrap.Contracts.LoanContracts;

public sealed record RegisterPaymentRequest(
    DateTime PaymentDate,
    decimal Amount);