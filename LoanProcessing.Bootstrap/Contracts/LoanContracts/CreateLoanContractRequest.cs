namespace LoanProcessing.Bootstrap.Contracts.LoanContracts;

public record CreateLoanContractRequest(Guid LoanApplicationId, DateTime StartDate);