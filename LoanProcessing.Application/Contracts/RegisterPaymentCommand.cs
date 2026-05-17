namespace LoanProcessing.Application.Contracts;

public record RegisterPaymentCommand(Guid LoanContractId, DateTime PaymentDate,decimal Amount);