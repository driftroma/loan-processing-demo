namespace LoanProcessing.Bootstrap.Contracts.LoanContracts;

public sealed record CreateLoanContractRequest(Guid LoanApplicationId, DateTime StartDate);