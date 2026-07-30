namespace LoanProcessing.Api.Tests.Contracts;

public sealed record ApiErrorResponse(
    string Code,
    string Message);
