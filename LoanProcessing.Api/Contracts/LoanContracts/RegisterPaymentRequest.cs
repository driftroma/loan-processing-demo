namespace LoanProcessing.Api.Contracts.LoanContracts;

public sealed record RegisterPaymentRequest(
    DateOnly PaymentDate,
    decimal Amount,
    string IdempotencyKey);