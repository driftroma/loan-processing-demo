namespace LoanProcessing.Application.LoanApplications;

public record CreateLoanApplicationCommand(
    Guid BorrowerId,
    int TermMonths,
    decimal RequestedAmount,
    DateTime CreatedAt
    );