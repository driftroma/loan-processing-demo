namespace LoanProcessing.Application.LoanApplications;

public record SubmitLoanApplicationCommand(
    Guid LoanApplicationId,
    DateTime SubmittedAt);