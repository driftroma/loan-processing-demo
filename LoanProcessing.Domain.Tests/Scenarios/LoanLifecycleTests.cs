using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Domain.Tests.Scenarios;

public class LoanLifecycleTests
{
     [Fact]
    public void HappyPath_FullLoanLifecycle_CompletesSuccessfully()
    {
        // Step 1: Create loan application
        var borrowerId = Guid.NewGuid();
        const string idempotencyKey = "abc";
        var createdAt = TestUtils.UtcDate(2026, 1, 1);
        var submittedAt = TestUtils.UtcDate(2026, 1, 2);
        var approvedAt = TestUtils.UtcDate(2026, 1, 3);
        var startDate = TestUtils.UtcDate(2026, 1, 4);

        const decimal requestedAmount = 1200m;
        const int termMonths = 12;

        var createApplicationResult = LoanApplication.Create(
            borrowerId,
            termMonths,
            requestedAmount,
            createdAt,
            "abc");

        Assert.True(createApplicationResult.IsSuccess, createApplicationResult.Message);

        var application = createApplicationResult.Value!;

        Assert.Equal(LoanApplicationStatus.Draft, application.Status);
        Assert.Equal(requestedAmount, application.RequestedAmount);
        Assert.Equal(termMonths, application.TermMonths);

        // Step 2: Submit loan application
        var submitResult = application.Submit(submittedAt);

        Assert.True(submitResult.IsSuccess, submitResult.Message);
        Assert.Equal(LoanApplicationStatus.Submitted, application.Status);
        Assert.Equal(submittedAt, application.SubmittedAt);

        // Step 3: Approve loan application
        var approveResult = application.Approve(approvedAt);

        Assert.True(approveResult.IsSuccess, approveResult.Message);
        Assert.Equal(LoanApplicationStatus.Approved, application.Status);
        Assert.Equal(approvedAt, application.ApprovedAt);
        
        // Step 4: Create loan contract from approved application
        var createContractResult = LoanContract.CreateFromApprovedApplication(
            application,
            DateOnly.FromDateTime(startDate.UtcDateTime));
        var markResult = application.MarkContractCreated();
        Assert.True(markResult.IsSuccess);

        Assert.True(createContractResult.IsSuccess, createContractResult.Message);

        var contract = createContractResult.Value!;

        Assert.Equal(LoanContractStatus.Active, contract.Status);
        Assert.Equal(application.Id, contract.LoanApplicationId);
        Assert.Equal(application.BorrowerId, contract.BorrowerId);
        Assert.Equal(requestedAmount, contract.Amount);
        Assert.Equal(termMonths, contract.TermMonths);

        Assert.Equal(termMonths, contract.ScheduleItems.Count);
        Assert.Equal(requestedAmount, contract.TotalScheduledAmount);
        Assert.Equal(requestedAmount, contract.RemainingAmount);
        Assert.Empty(contract.Payments);

        // Step 5: Register full payment
        var paymentDate = startDate.AddMonths(termMonths);
        
        var registerPaymentResult = contract.RegisterPayment(
            DateOnly.FromDateTime(paymentDate.UtcDateTime),
            requestedAmount,
            paymentDate,
            idempotencyKey);

        Assert.True(registerPaymentResult.IsSuccess, registerPaymentResult.Message);

        Assert.Single(contract.Payments);
        Assert.Equal(requestedAmount, contract.TotalPaymentsAmount);
        Assert.Equal(0m, contract.RemainingAmount);

        // Step 6: Calculate debt after full payment
        var debtResult = contract.DebtOn(DateOnly.FromDateTime(paymentDate.UtcDateTime));

        Assert.True(debtResult.IsSuccess, debtResult.Message);
        Assert.Equal(0m, debtResult.Value);

        // Step 7: Close contract
        var closeResult = contract.CloseLoanContract(paymentDate);

        Assert.True(closeResult.IsSuccess, closeResult.Message);
        Assert.Equal(LoanContractStatus.Closed, contract.Status);
        Assert.Equal(paymentDate, contract.CloseDate);
        Assert.Equal(
            LoanApplicationStatus.ContractCreated,
            application.Status);
    }
}