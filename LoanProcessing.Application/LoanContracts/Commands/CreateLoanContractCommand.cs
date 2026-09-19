namespace LoanProcessing.Application.LoanContracts.Commands;

public record CreateLoanContractCommand(
    Guid LoanApplicationId,
    DateOnly StartDate);