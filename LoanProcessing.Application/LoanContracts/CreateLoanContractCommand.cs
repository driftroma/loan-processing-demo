namespace LoanProcessing.Application.LoanContracts;

public record CreateLoanContractCommand(
    Guid LoanApplicationId,
    DateOnly StartDate);