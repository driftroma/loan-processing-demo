namespace LoanProcessing.Application.LoanApplications;

public record ApproveLoanApplicationCommand(
    Guid LoanApplicationId,
    DateTime ApprovedAt);