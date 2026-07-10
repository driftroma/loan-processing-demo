namespace LoanProcessing.Api.Contracts.LoanApplications;

public sealed record CreateLoanApplicationRequest(
    Guid BorrowerId,
    int TermMonths,
    decimal RequestedAmount,
    DateTime CreatedAt,
    string IdempotencyKey);