namespace LoanProcessing.Application.LoanApplications.Commands;

public record ApproveLoanApplicationCommand(
    Guid LoanApplicationId);