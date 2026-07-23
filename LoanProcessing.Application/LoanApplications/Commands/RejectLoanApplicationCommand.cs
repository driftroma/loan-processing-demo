namespace LoanProcessing.Application.LoanApplications.Commands;

public record RejectLoanApplicationCommand(
    Guid LoanApplicationId,
    string Reason);