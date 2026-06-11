namespace LoanProcessing.Bootstrap.Contracts.LoanApplications;

public record RejectLoanApplicationRequest(
    DateTime RejectDate,
    string RejectReason);