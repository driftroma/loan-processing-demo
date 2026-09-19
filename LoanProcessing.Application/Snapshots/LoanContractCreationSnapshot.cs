namespace LoanProcessing.Application.Snapshots;

public sealed record LoanContractCreationSnapshot(
    Guid Id,
    Guid LoanApplicationId,
    DateOnly StartDate);