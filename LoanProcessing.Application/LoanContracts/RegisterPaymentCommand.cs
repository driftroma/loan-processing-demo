namespace LoanProcessing.Application.LoanContracts;

public record RegisterPaymentCommand(
    Guid LoanContractId,
    DateOnly EffectiveDate,
    decimal Amount,
    string IdempotencyKey);