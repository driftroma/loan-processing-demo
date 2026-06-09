namespace LoanProcessing.Application.LoanApplications.Commands;

public record SubmitLoanApplicationCommand(
    Guid LoanApplicationId,
    DateTime SubmittedAt);