namespace LoanProcessing.Application.Applications;

public record CreateLoanApplicationCommand(
    Guid BorrowerId,
    int TermMonths,
    decimal RequestedAmount,
    DateTime CreatedAt
    );