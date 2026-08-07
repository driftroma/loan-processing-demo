using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using LoanProcessing.Api.Contracts.LoanContracts;
using LoanProcessing.Api.Tests.Contracts;
using LoanProcessing.Api.Tests.Factories;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;
using LoanProcessing.Infrastructure.Persistence;
using LoanProcessing.Testing;
using LoanProcessing.Testing.Builders;
using LoanProcessing.Testing.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LoanProcessing.Api.Tests;


[Collection(ApiTestContainerCollection.Name)]
public class LoanContractsApiTestContainerTests : ApiTestContainerTestBase

{
    public LoanContractsApiTestContainerTests(
        ApiTestСontainerWebApplicationFactory factory)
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
            .ReadFromJsonAsync<CreateLoanContractResponse>();

        createContractResponse.Should().NotBeNull();
        createContractResponse!.Id.Should().NotBeEmpty();

        // Act: get created contract
        var getResponse = await Client.GetAsync(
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
    public async Task RegisterPayment_WhenTwoPaymentsAreConcurrent_AllowsOneAndRejectsOtherWith409()
    {
        // Arrange

        var loanApplication = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .Build();
        
        using (var scope = Factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<LoanProcessingDbContext>();

            dbContext.Set<LoanApplication>().Add(loanApplication);

            await dbContext.SaveChangesAsync();
        }
        
        var loanContract =  LoanContractBuilder
            .Active()
            .WithApplication(loanApplication)
            .WithRequestedAmount(loanApplication.RequestedAmount)
            .Build();
        
        using (var scope = Factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<LoanProcessingDbContext>();

            dbContext.Set<LoanContract>().Add(loanContract);

            await dbContext.SaveChangesAsync();
        }
        
        var paymentDate = TestDates.ContractStartDate;

        var paymentRequest = new RegisterPaymentRequest(
            PaymentDate: paymentDate.AddDays(1),
            Amount: 1000m);

        // Act
        var firstPaymentTask = Client.PostAsJsonAsync(
            $"/api/loan-contracts/{loanContract.Id}/payments",
            paymentRequest);

        var secondPaymentTask = Client.PostAsJsonAsync(
            $"/api/loan-contracts/{loanContract.Id}/payments",
            paymentRequest);

        var responses = await Task.WhenAll(firstPaymentTask, secondPaymentTask);

        // Assert
        responses.Should().ContainSingle(x => x.StatusCode == HttpStatusCode.NoContent);
        responses.Should().ContainSingle(x => x.StatusCode == HttpStatusCode.Conflict);

        using var assertScope = Factory.Services.CreateScope();

        var assertDbContext = assertScope.ServiceProvider
            .GetRequiredService<LoanProcessingDbContext>();

        var savedContract = await assertDbContext.Set<LoanContract>()
            .Include(x => x.Payments)
            .SingleAsync(x => x.Id == loanContract.Id);

        savedContract.Payments.Should().ContainSingle();
        savedContract.TotalPaymentsAmount.Should().Be(1000m);
        savedContract.RemainingAmount.Should().Be(0m);
        
        var conflictResponse = responses.Single(
            x => x.StatusCode == HttpStatusCode.Conflict);

        var error = await conflictResponse.Content
            .ReadFromJsonAsync<ApiErrorResponse>();

        error!.Code.Should().Be(
            LoanErrors.LoanContractConcurrencyConflict.Code);
    }
}