namespace LoanProcessing.Bootstrap.Contracts.LoanApplications;

public record SubmitLoanApplicationRequest(
    Guid LoanApplicationId,
    DateTime SubmitDate);