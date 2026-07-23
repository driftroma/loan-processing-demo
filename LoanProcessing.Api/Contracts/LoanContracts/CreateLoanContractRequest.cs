namespace LoanProcessing.Api.Contracts.LoanContracts;

public sealed record CreateLoanContractRequest(Guid LoanApplicationId, DateOnly StartDate);