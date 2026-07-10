namespace LoanProcessing.Api.Contracts.LoanContracts;

public sealed record RegisterPaymentRequest(
    DateTime PaymentDate,
    decimal Amount);