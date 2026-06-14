using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using LoanProcessing.Application.Common;
using LoanProcessing.Bootstrap.Contracts.LoanContracts;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Api.Tests;

public class LoanContractsControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public LoanContractsControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }
    
    [Fact]
    public async Task CreateContract_ShouldReturn404_WhenApplicationNotFound()
    {
        // Arrange
        _factory.Clear();

        _factory.SetCreateContractResult(
            Result<Guid>.Failed(NotFoundErrors.LoanApplicationNotFound));

        var client = _factory.CreateClient();

        var request = new CreateLoanContractRequest(
            LoanApplicationId: Guid.NewGuid(),
            StartDate: new DateTime(2026, 1, 2, 10, 0, 0, DateTimeKind.Utc));

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/loan-contracts",
            request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
    
    [Fact]
    public async Task CreateContract_ShouldReturn400_WhenServiceReturnsValidationError()
    {
        // Arrange
        _factory.Clear();

        var createApplicationResult = LoanApplication.Create(
            borrowerId: Guid.NewGuid(),
            termMonths: 12,
            requestedAmount: 1000m,
            createdAt: new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc));

        createApplicationResult.IsSuccess.Should().BeTrue();

        var loanApplication = createApplicationResult.Value!;

        _factory.AddLoanApplication(loanApplication);

        _factory.SetCreateContractResult(
            Result<Guid>.Failed(LoanErrors.LoanApplicationApprovedAtMissing));

        var client = _factory.CreateClient();

        var request = new CreateLoanContractRequest(
            LoanApplicationId: loanApplication.Id,
            StartDate: new DateTime(2026, 1, 2, 10, 0, 0, DateTimeKind.Utc));

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/loan-contracts",
            request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
    
    [Fact]
    public async Task CreateContract_ShouldReturn200_WhenApplicationApproved()
    {
        // Arrange
        _factory.Clear();

        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var submittedAt = createdAt.AddDays(1);
        var approvedAt = submittedAt.AddDays(1);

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

        _factory.AddLoanApplication(loanApplication);

        var expectedContractId = Guid.NewGuid();

        _factory.SetCreateContractResult(
            Result<Guid>.Success(expectedContractId));

        var client = _factory.CreateClient();

        var request = new CreateLoanContractRequest(
            LoanApplicationId: loanApplication.Id,
            StartDate: approvedAt.AddDays(1));

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/loan-contracts",
            request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content
            .ReadFromJsonAsync<CreateLoanContractResponse>();

        result.Should().NotBeNull();
        result!.Id.Should().Be(expectedContractId);
    }
}