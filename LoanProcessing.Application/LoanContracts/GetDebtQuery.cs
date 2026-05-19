namespace LoanProcessing.Application.LoanContracts;

public record GetDebtQuery(
    Guid LoanContractId,
    DateTime OnDate);