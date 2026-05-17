namespace LoanProcessing.Application.Contracts;

public record CreateLoanContractCommand(Guid LoanApplicationId, DateTime StartDate);