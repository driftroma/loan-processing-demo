namespace LoanProcessing.Bootstrap.Contracts.LoanApplications;

public record ApproveLoanApplicationRequest(
    Guid LoanApplicationId,
    DateTime SubmitDate);