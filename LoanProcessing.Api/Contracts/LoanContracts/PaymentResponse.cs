namespace LoanProcessing.Api.Contracts.LoanContracts;

public sealed record PaymentResponse(
    Guid Id,
    Guid LoanContractId,
    DateOnly EffectiveDate,
    decimal Amount,
    DateTimeOffset RecordedAt);