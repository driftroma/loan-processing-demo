using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Infrastructure.Tests.Factories;

public static class TestDataFactory
{
    public static LoanApplication CreateApprovedApplication(
        DateTimeOffset createdAt,
        DateTimeOffset submittedAt,
        DateTimeOffset approvedAt,
        decimal requestedAmount = 1200m,
        int termMonths = 12)
    {
        var createResult = LoanApplication.Create(
            Guid.NewGuid(),
            termMonths,
            requestedAmount,
            createdAt,
            "abc");
        
        if (createResult.IsFailed)
            throw new InvalidOperationException(createResult.Message);
        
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
        DateTimeOffset createdAt)
    {
        var createResult = LoanApplication.Create(
            Guid.NewGuid(),
            12,
            1200m,
            createdAt,
            "abc");
        if (createResult.IsFailed)
            throw new InvalidOperationException(createResult.Message);
        
        var application = createResult.Value!;

        return application;
    }
    
    public static LoanContract CreateContractFromApprovedApplication(
        LoanApplication application,
        DateOnly startDate)
    {
        var createContractResult =
            LoanContract.CreateFromApprovedApplication(application, startDate);

        if (createContractResult.IsFailed)
            throw new InvalidOperationException(createContractResult.Message);

        return createContractResult.Value!;
    }
    
    public static LoanContract CreateContractWithPaymentFromApprovedApplication(
        LoanApplication application,
        DateOnly startDate,
        decimal paymentAmount,
        DateOnly paymentDate)
    {
        var createContractResult =
            LoanContract.CreateFromApprovedApplication(application, startDate);
        
        if (createContractResult.IsFailed)
            throw new InvalidOperationException(createContractResult.Message);
        
        var contract = createContractResult.Value!;
        var registerPaymentResult = contract.RegisterPayment(paymentDate, paymentAmount, paymentDate.ToUtcDateTimeOffset());
        if (registerPaymentResult.IsFailed)
            throw new InvalidOperationException(registerPaymentResult.Message);
        
        return contract;
    }
}