namespace LoanProcessing.Application.LoanApplications.Commands;

public record SubmitLoanApplicationCommand(
    Guid LoanApplicationId);