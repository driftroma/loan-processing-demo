using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using LoanProcessing.Api.Tests.Helper;
using LoanProcessing.Application.Common;
using LoanProcessing.Bootstrap.Contracts.LoanContracts;
using LoanProcessing.Common;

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

        var client = _factory.CreateClient();
        _factory.SetCreateContractResult(Result<Guid>.Failed(NotFoundErrors.LoanApplicationNotFound));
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
    public async Task CreateContract_ShouldReturn400_WhenHandlerReturnsValidationError()
    {
        // Arrange
        _factory.Clear();
        
        var loanApplication = ApplicationHelper.CreateDraftApplication();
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
    public async Task CreateContract_ShouldReturn409_WhenHandlerReturnsConflictError()
    {
        // Arrange
        _factory.Clear();
        var loanApplication = ApplicationHelper.CreateDraftApplication();
        _factory.AddLoanApplication(loanApplication);
        _factory.SetCreateContractResult(
            Result<Guid>.Failed(LoanErrors.LoanApplicationStatusInvalid));

        var client = _factory.CreateClient();

        var request = new CreateLoanContractRequest(
            LoanApplicationId: loanApplication.Id,
            StartDate: new DateTime(2026, 1, 2, 10, 0, 0, DateTimeKind.Utc));

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/loan-contracts",
            request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
    
    [Fact]
    public async Task CreateContract_ShouldReturn201_WhenSuccess()
    {
        // Arrange
        _factory.Clear();

        var loanApplication = ApplicationHelper.CreateDraftApplication();
        _factory.AddLoanApplication(loanApplication);

        var expectedContractId = Guid.NewGuid();

        _factory.SetCreateContractResult(
            Result<Guid>.Success(expectedContractId));

        var client = _factory.CreateClient();

        var request = new CreateLoanContractRequest(
            LoanApplicationId: loanApplication.Id,
            StartDate: new DateTime(2026, 1, 2, 10, 0, 0, DateTimeKind.Utc));

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/loan-contracts",
            request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var result = await response.Content
            .ReadFromJsonAsync<CreateLoanContractResponse>();

        result.Should().NotBeNull();
        result!.Id.Should().Be(expectedContractId);
    }
    
}