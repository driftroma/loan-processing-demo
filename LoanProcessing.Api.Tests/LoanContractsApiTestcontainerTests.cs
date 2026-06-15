using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using LoanProcessing.Bootstrap.Contracts.LoanContracts;
using LoanProcessing.Bootstrap.Responses;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace LoanProcessing.Api.Tests;


[Collection(ApiTestcontainerCollection.Name)]
public class LoanContractsApiTestcontainerTests
    : IClassFixture<ApiTestcontainerWebApplicationFactory>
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

        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var submittedAt = createdAt.AddDays(1);
        var approvedAt = submittedAt.AddDays(1);
        var contractStartDate = approvedAt.AddDays(1);

        var createApplicationResult = LoanApplication.Create(
            borrowerId: Guid.NewGuid(),
            termMonths: 12,
            requestedAmount: 1000m,
            createdAt: createdAt);

        createApplicationResult.IsSuccess.Should().BeTrue();

        var loanApplication = createApplicationResult.Value!;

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
        loadedContract.Amount.Should().Be(loanApplication.RequestedAmount);
        loadedContract.TermMonths.Should().Be(loanApplication.TermMonths);
        loadedContract.StartDate.Should().Be(contractStartDate);
        loadedContract.CloseDate.Should().BeNull();

        loadedContract.PaymentScheduleItems.Should().NotBeNull();
        loadedContract.PaymentScheduleItems.Should().HaveCount(loanApplication.TermMonths);

        loadedContract.PaymentDetails.Should().NotBeNull();
        loadedContract.PaymentDetails.Should().BeEmpty();
    }
}