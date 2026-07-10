namespace LoanProcessing.Application.LoanApplications.Commands;

public record CreateLoanApplicationCommand(
    Guid BorrowerId,
    int TermMonths,
    decimal RequestedAmount,
    DateTime CreatedAt,
    string IdempotencyKey);