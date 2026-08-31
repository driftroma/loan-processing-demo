using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using LoanProcessing.Api.Contracts.LoanContracts;
using LoanProcessing.Api.Tests.Factories;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Infrastructure.Persistence;
using LoanProcessing.Testing.Builders;
using LoanProcessing.Testing.Common;
using Microsoft.Extensions.DependencyInjection;

namespace LoanProcessing.Api.Tests;


[Collection(ApiTestContainerCollection.Name)]
public class LoanContractsApiTestContainerTests : ApiTestContainerTestBase

{
    public LoanContractsApiTestContainerTests(
        ApiTestContainerWebApplicationFactory factory)
        : base(factory)
    {
    }
    
    [Fact]
    public async Task CreateContract_WhenApplicationIsApproved_Returns201AndPersistsContract()
    {
        // Arrange
        var loanApplication =  LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();
        
      
        var contractStartDate = TestDates.ContractStartDate;
        
        using (var scope = Factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<LoanProcessingDbContext>();

            dbContext.Set<LoanApplication>().Add(loanApplication);

            await dbContext.SaveChangesAsync();
        }
        
        var request = new CreateLoanContractRequest(
            LoanApplicationId: loanApplication.Id,
            StartDate: contractStartDate);

        // Act: create contract
        var createResponse = await Client.PostAsJsonAsync(
            "/api/loan-contracts",
            request);

        // Assert: create response
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var createContractResponse = await createResponse.Content
            .ReadFromJsonAsync<CreateLoanContractResponse>(TestJson.Options);

        createContractResponse.Should().NotBeNull();
        createContractResponse!.Id.Should().NotBeEmpty();

        // Act: get created contract
        var getResponse = await Client.GetAsync(
            $"/api/loan-contracts/{createContractResponse.Id}");

        // Assert: get response
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var loadedContract = await getResponse.Content
            .ReadFromJsonAsync<LoanContractDetailResponse>(TestJson.Options);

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
}