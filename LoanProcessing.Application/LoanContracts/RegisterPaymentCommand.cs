namespace LoanProcessing.Application.LoanContracts;

public record RegisterPaymentCommand(
    Guid LoanContractId,
    DateTime PaymentDate,
    decimal Amount);