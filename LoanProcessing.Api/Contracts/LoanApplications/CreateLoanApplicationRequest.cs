namespace LoanProcessing.Api.Contracts.LoanApplications;

public sealed record CreateLoanApplicationRequest(
    Guid BorrowerId,
    int TermMonths,
    decimal RequestedAmount,
    string IdempotencyKey);