namespace LoanProcessing.Bootstrap.Contracts.LoanApplications;

public record RejectLoanApplicationRequest(
    Guid LoanApplicationId,
    DateTime RejectDate,
    string RejectReason);