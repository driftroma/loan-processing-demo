namespace LoanProcessing.Application.LoanApplications.Commands;

public record RejectLoanApplicationCommand(
    Guid LoanApplicationId,
    DateTime RejectedAt,
    string Reason);