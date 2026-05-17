namespace LoanProcessing.Application.Contracts;

public record GetDebtQuery(Guid LoanContractId, DateTime OnDate);