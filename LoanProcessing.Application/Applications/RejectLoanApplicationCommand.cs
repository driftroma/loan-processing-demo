namespace LoanProcessing.Application.Applications;

public record RejectLoanApplicationCommand(DateTime RejectedAt,string Reason,Guid LoanApplicationId);