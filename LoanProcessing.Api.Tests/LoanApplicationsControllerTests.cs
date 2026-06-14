using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using LoanProcessing.Bootstrap.Contracts.LoanApplications;
using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Api.Tests;

public class LoanApplicationsControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public LoanApplicationsControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetById_ShouldReturn200_WhenApplicationExists()
    {
        // Arrange
        _factory.Clear();

        var createResult = LoanApplication.Create(
            borrowerId: Guid.NewGuid(),
            termMonths: 12,
            requestedAmount: 1000m,
            createdAt: DateTime.UtcNow);

        createResult.IsSuccess.Should().BeTrue();

        var loanApplication = createResult.Value!;
        _factory.AddLoanApplication(loanApplication);

        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/loan-applications/{loanApplication.Id}");

        // Assert
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<LoanApplicationListItemResponse>();

        result.Should().NotBeNull();
        result!.Id.Should().Be(loanApplication.Id);
        result.BorrowerId.Should().Be(loanApplication.BorrowerId);
        result.TermMonths.Should().Be(loanApplication.TermMonths);
        result.RequestedAmount.Should().Be(loanApplication.RequestedAmount);
        result.Status.Should().Be(LoanApplicationStatusDtoEnum.Draft);
    }
    
    [Fact]
    public async Task GetById_ShouldReturn404_WhenApplicationNotFound()
    {
        // Arrange
        _factory.Clear();
        var loanApplicationId = Guid.NewGuid();
        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/loan-applications/{loanApplicationId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
    
    [Fact]
    public async Task Create_ShouldReturn400_WhenValidationError()
    {
        // Arrange
        _factory.Clear();

        var createRequest = new CreateLoanApplicationRequest(
            BorrowerId: Guid.NewGuid(),
            TermMonths: -1,
            RequestedAmount: 1000m,
            CreatedAt: DateTime.UtcNow);

        var client = _factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/loan-applications",
            createRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}