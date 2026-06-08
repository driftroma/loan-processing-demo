using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Infrastructure.Tests;

public static class TestDataFactory
{
    public static LoanApplication CreateApprovedApplication(
        DateTime createdAt,
        DateTime submittedAt,
        DateTime approvedAt,
        decimal paymentAmount = 1200m,
        int termMonths = 12)
    {
        var createResult = LoanApplication.Create(
            Guid.NewGuid(),
            termMonths,
            paymentAmount,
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
    
    public static LoanApplication CreateDraftApplication(
        DateTime createdAt)
    {
        var createResult = LoanApplication.Create(
            Guid.NewGuid(),
            12,
            1200m,
            createdAt);
        var application = createResult.Value!;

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
    
    public static LoanContract CreateContractWithPaymentFromApprovedApplication(
        LoanApplication application,
        DateTime startDate,
        decimal paymentAmount,
        DateTime paymentDate)
    {
        var createContractResult =
            LoanContract.CreateFromApprovedApplication(application, startDate);
        
        if (createContractResult.IsFailed)
            throw new InvalidOperationException(createContractResult.Message);
        
        var contract = createContractResult.Value!;
        contract.RegisterPayment(paymentDate, paymentAmount);
        return contract;
    }
}