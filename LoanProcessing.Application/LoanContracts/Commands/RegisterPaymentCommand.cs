namespace LoanProcessing.Application.LoanContracts.Commands;

public record RegisterPaymentCommand(
    Guid LoanContractId,
    DateOnly EffectiveDate,
    decimal Amount,
    string IdempotencyKey);