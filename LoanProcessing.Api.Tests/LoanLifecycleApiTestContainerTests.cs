using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using LoanProcessing.Api.Contracts.LoanApplications;
using LoanProcessing.Api.Contracts.LoanContracts;
using LoanProcessing.Api.Tests.Factories;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;
using LoanProcessing.Infrastructure.Persistence;
using LoanProcessing.Testing.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LoanProcessing.Api.Tests;


[Collection(ApiTestContainerCollection.Name)]
public class LoanLifecycleApiTestContainerTests
    : ApiTestContainerTestBase
{
    public LoanLifecycleApiTestContainerTests(
        ApiTestContainerWebApplicationFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task FullLoanLifecycle_ShouldCompleteSuccessfully()
    {
        // Arrange

        var borrowerId = Guid.NewGuid();
        const string idempotencyToken = "abc";

        // ===========================
        // 1. Create Loan Application
        // ===========================

        var createApplicationRequest =
            new CreateLoanApplicationRequest(
                BorrowerId: borrowerId,
                TermMonths: 12,
                RequestedAmount: 1200m,
                IdempotencyKey: Guid.NewGuid().ToString());
        
        Factory.Clock.UtcNow = TestTime.CreatedAt;
        var createApplicationResponse =
            await Client.PostAsJsonAsync(
                "/api/loan-applications",
                createApplicationRequest);


        createApplicationResponse.StatusCode
            .Should()
            .Be(HttpStatusCode.Created);


        var applicationResponse =
            await createApplicationResponse.Content
                .ReadFromJsonAsync<CreateLoanApplicationResponse>();


        applicationResponse.Should().NotBeNull();


        var applicationId = applicationResponse!.Id;



        // ===========================
        // 2. Submit Application
        // ===========================
        Factory.Clock.UtcNow = TestTime.SubmittedAt;
        var submitResponse =
            await Client.PostAsync(
                $"/api/loan-applications/{applicationId}/submit",
                null);


        submitResponse.StatusCode
            .Should()
            .Be(HttpStatusCode.NoContent);



        // ===========================
        // 3. Approve Application
        // ===========================
        Factory.Clock.UtcNow = TestTime.ApprovedAt;
        var approveResponse =
            await Client.PostAsync(
                $"/api/loan-applications/{applicationId}/approve",
                null);


        approveResponse.StatusCode
            .Should()
            .Be(HttpStatusCode.NoContent);



        // ===========================
        // 4. Create Contract
        // ===========================
        Factory.Clock.UtcNow = TestTime.LoanContractCreated;
        var createContractRequest =
            new CreateLoanContractRequest(
                LoanApplicationId: applicationId,
                StartDate: TestDates.ContractStartDate);


        var createContractResponse =
            await Client.PostAsJsonAsync(
                "/api/loan-contracts",
                createContractRequest);


        createContractResponse.StatusCode
            .Should()
            .Be(HttpStatusCode.Created);


        var contractResponse =
            await createContractResponse.Content
                .ReadFromJsonAsync<CreateLoanContractResponse>();


        contractResponse.Should().NotBeNull();


        var contractId = contractResponse!.Id;



        // ===========================
        // 5. Register full payment
        // ===========================

        // ВАЖНО:
        // PaymentDate должен быть <= фактической даты закрытия.
        // Иначе CloseLoanContract упадёт:
        // closeDate < LastPaymentDate
        Factory.Clock.UtcNow = TestTime.PaymentRecordedAt;
        var paymentRequest =
            new RegisterPaymentRequest(
                PaymentDate: TestDates.PaymentEffectiveDate,
                Amount: 1200m,
                idempotencyToken);


        var paymentResponse =
            await Client.PostAsJsonAsync(
                $"/api/loan-contracts/{contractId}/payments",
                paymentRequest);


        paymentResponse.StatusCode
            .Should()
            .Be(HttpStatusCode.NoContent);



        // ===========================
        // 6. Close Contract
        // ===========================
        Factory.Clock.UtcNow = TestTime.ClosedAt;
        var closeResponse =
            await Client.PostAsync(
                $"/api/loan-contracts/{contractId}/close",
                null);


        closeResponse.StatusCode
            .Should()
            .Be(HttpStatusCode.NoContent);



        // ===========================
        // Assert database state
        // ===========================

        using var scope =
            Factory.Services.CreateScope();


        var dbContext =
            scope.ServiceProvider
                .GetRequiredService<LoanProcessingDbContext>();



        var application =
            await dbContext.LoanApplications
                .AsNoTracking()
                .SingleAsync(
                    x => x.Id == applicationId);



        var contract =
            await dbContext.LoanContracts
                .AsNoTracking()
                .Include(x => x.Payments)
                .SingleAsync(
                    x => x.Id == contractId);



        // После создания договора:
        // Approved -> ContractCreated

        application.Status
            .Should()
            .Be(LoanApplicationStatus.ContractCreated);



        contract.Status
            .Should()
            .Be(LoanContractStatus.Closed);

        contract.Payments
            .Should()
            .HaveCount(1);



        contract.Payments
            .Single()
            .Amount
            .Should()
            .Be(1200m);



        var debt =
            contract.DebtOn(
                DateOnly.FromDateTime(TestTime.ClosedAt.UtcDateTime));


        debt.Value.Should()
            .Be(0);
        
        application.CreatedAt
            .Should()
            .Be(TestTime.CreatedAt);


        application.SubmittedAt
            .Should()
            .Be(TestTime.SubmittedAt);


        application.ApprovedAt
            .Should()
            .Be(TestTime.ApprovedAt);
        
        contract.CloseDate
            .Should()
            .Be(TestTime.ClosedAt);
    }
}