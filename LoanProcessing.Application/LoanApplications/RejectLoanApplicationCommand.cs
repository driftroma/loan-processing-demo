namespace LoanProcessing.Application.LoanApplications;

public record RejectLoanApplicationCommand(
    Guid LoanApplicationId,
    DateTime RejectedAt,
    string Reason);