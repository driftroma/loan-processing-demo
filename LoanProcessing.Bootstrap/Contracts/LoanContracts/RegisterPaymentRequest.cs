namespace LoanProcessing.Bootstrap.Contracts.LoanContracts;

public record RegisterPaymentRequest(
    DateTime PaymentDate,
    decimal Amount);