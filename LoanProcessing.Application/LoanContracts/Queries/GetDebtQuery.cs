namespace LoanProcessing.Application.LoanContracts.Queries;

public record GetDebtQuery(
    Guid LoanContractId,
    DateTime OnDate);