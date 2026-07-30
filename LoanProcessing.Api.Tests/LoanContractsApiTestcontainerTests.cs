using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using LoanProcessing.Api.Contracts.LoanContracts;
using LoanProcessing.Api.Tests.Factories;
using LoanProcessing.Api.Tests.Helper;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;
using LoanProcessing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LoanProcessing.Api.Tests;


[Collection(ApiTestcontainerCollection.Name)]
public class LoanContractsApiTestcontainerTests

{
    private readonly ApiTestcontainerWebApplicationFactory _factory;

    public LoanContractsApiTestcontainerTests(ApiTestcontainerWebApplicationFactory factory)
    {
        _factory = factory;
    }
    
    [Fact]
    public async Task CreateContract_ShouldReturn201_WhenApplicationApproved()
    {
        // Arrange
        await _factory.ResetDatabaseAsync();
        
        var loanApplication = ApplicationHelper.CreateDraftApplication();
        var submittedAt = loanApplication.CreatedAt.AddDays(1);
        var approvedAt = submittedAt.AddDays(1);
        var contractStartDate = approvedAt.AddDays(1).ToUtcDateOnly();

        var submitResult = loanApplication.Submit(submittedAt);
        submitResult.IsSuccess.Should().BeTrue();

        var approveResult = loanApplication.Approve(approvedAt);
        approveResult.IsSuccess.Should().BeTrue();

        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<LoanProcessingDbContext>();

            dbContext.Set<LoanApplication>().Add(loanApplication);

            await dbContext.SaveChangesAsync();
        }

        var client = _factory.CreateClient();

        var request = new CreateLoanContractRequest(
            LoanApplicationId: loanApplication.Id,
            StartDate: contractStartDate);

        // Act: create contract
        var createResponse = await client.PostAsJsonAsync(
            "/api/loan-contracts",
            request);

        // Assert: create response
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var createContractResponse = await createResponse.Content
            .ReadFromJsonAsync<CreateLoanContractResponse>();

        createContractResponse.Should().NotBeNull();
        createContractResponse!.Id.Should().NotBeEmpty();

        // Act: get created contract
        var getResponse = await client.GetAsync(
            $"/api/loan-contracts/{createContractResponse.Id}");

        // Assert: get response
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var loadedContract = await getResponse.Content
            .ReadFromJsonAsync<LoanContractDetailResponse>();

        loadedContract.Should().NotBeNull();

        loadedContract!.Id.Should().Be(createContractResponse.Id);
        loadedContract.LoanApplicationId.Should().Be(loanApplication.Id);
        loadedContract.BorrowerId.Should().Be(loanApplication.BorrowerId);
        loadedContract.RequestedAmount.Should().Be(loanApplication.RequestedAmount);
        loadedContract.TermMonths.Should().Be(loanApplication.TermMonths);
        loadedContract.StartDate.Should().Be(contractStartDate);
        loadedContract.CloseDate.Should().BeNull();

        loadedContract.PaymentScheduleItems.Should().NotBeNull();
        loadedContract.PaymentScheduleItems.Should().HaveCount(loanApplication.TermMonths);

        loadedContract.Payments.Should().NotBeNull();
        loadedContract.Payments.Should().BeEmpty();
    }
    
    [Fact]
    public async Task TwoConcurrentPayments_ShouldAllowOnlyOnePayment_AndReturn409ForSecond()
    {
        // Arrange
        await _factory.ResetDatabaseAsync();

        var client = _factory.CreateClient();

        var loanApplication = ApplicationHelper.CreateDraftApplication(
            createdAt: new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero),
            termMonths: 12,
            requestedAmount: 1000m);

        var submittedAt = loanApplication.CreatedAt.AddDays(1);
        var approvedAt = submittedAt.AddDays(1);
        var contractStartDate = approvedAt.AddDays(1);

        loanApplication.Submit(submittedAt).IsSuccess.Should().BeTrue();
        loanApplication.Approve(approvedAt).IsSuccess.Should().BeTrue();

        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<LoanProcessingDbContext>();

            dbContext.Set<LoanApplication>().Add(loanApplication);

            await dbContext.SaveChangesAsync();
        }

        var createContractRequest = new CreateLoanContractRequest(
            LoanApplicationId: loanApplication.Id,
            StartDate: contractStartDate.ToUtcDateOnly());

        var createContractResponse = await client.PostAsJsonAsync(
            "/api/loan-contracts",
            createContractRequest);

        createContractResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var createdContract = await createContractResponse.Content
            .ReadFromJsonAsync<CreateLoanContractResponse>();

        createdContract.Should().NotBeNull();

        var contractId = createdContract!.Id;

        var paymentDate = contractStartDate.AddDays(1).ToUtcDateOnly();

        var paymentRequest = new RegisterPaymentRequest(
            PaymentDate: paymentDate,
            Amount: 1000m);

        // Act
        var firstPaymentTask = client.PostAsJsonAsync(
            $"/api/loan-contracts/{contractId}/payments",
            paymentRequest);

        var secondPaymentTask = client.PostAsJsonAsync(
            $"/api/loan-contracts/{contractId}/payments",
            paymentRequest);

        var responses = await Task.WhenAll(firstPaymentTask, secondPaymentTask);

        // Assert
        responses.Should().ContainSingle(x => x.StatusCode == HttpStatusCode.NoContent);
        responses.Should().ContainSingle(x => x.StatusCode == HttpStatusCode.Conflict);

        using var assertScope = _factory.Services.CreateScope();

        var assertDbContext = assertScope.ServiceProvider
            .GetRequiredService<LoanProcessingDbContext>();

        var savedContract = await assertDbContext.Set<LoanContract>()
            .Include(x => x.Payments)
            .SingleAsync(x => x.Id == contractId);

        savedContract.Payments.Should().ContainSingle();
        savedContract.TotalPaymentsAmount.Should().Be(1000m);
        savedContract.RemainingAmount.Should().Be(0m);
    }
}