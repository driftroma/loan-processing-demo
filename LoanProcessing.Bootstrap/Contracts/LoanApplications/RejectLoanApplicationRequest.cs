namespace LoanProcessing.Bootstrap.Contracts.LoanApplications;

public record RejectLoanApplicationRequest(
    DateTime RejectedAt,
    string RejectReason);