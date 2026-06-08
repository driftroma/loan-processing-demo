namespace LoanProcessing.Bootstrap.Contracts.LoanApplications;

public sealed record CreateLoanApplicationRequest(
    Guid BorrowerId,
    int TermMonths,
    decimal RequestedAmount,
    DateTime CreatedAt);