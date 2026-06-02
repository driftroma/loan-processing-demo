using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Infrastructure.Tests;

public static class TestDataFactory
{
    public static LoanApplication CreateApprovedApplication(
        DateTime createdAt,
        DateTime submittedAt,
        DateTime approvedAt,
        decimal amount = 1200m,
        int termMonths = 12)
    {
        var createResult = LoanApplication.Create(
            Guid.NewGuid(),
            termMonths,
            amount,
            createdAt);
        var application = createResult.Value!;
        var submitResult = application.Submit(submittedAt);
        if (submitResult.IsFailed)
            throw new InvalidOperationException(submitResult.Message);

        var approveResult = application.Approve(approvedAt);
        if (approveResult.IsFailed)
            throw new InvalidOperationException(approveResult.Message);

        return application;
    }
    
    public static LoanContract CreateContractFromApprovedApplication(
        LoanApplication application,
        DateTime startDate)
    {
        var createContractResult =
            LoanContract.CreateFromApprovedApplication(application, startDate);

        if (createContractResult.IsFailed)
            throw new InvalidOperationException(createContractResult.Message);

        return createContractResult.Value!;
    }
}