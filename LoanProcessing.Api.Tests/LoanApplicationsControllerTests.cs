using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using LoanProcessing.Bootstrap.Contracts.LoanApplications;
using LoanProcessing.Domain.Applications;
using Xunit;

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
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<LoanApplicationListItemResponse>();

        result.Should().NotBeNull();
        result!.Id.Should().Be(loanApplication.Id);
        result.BorrowerId.Should().Be(loanApplication.BorrowerId);
        result.TermMonths.Should().Be(loanApplication.TermMonths);
        result.RequestedAmount.Should().Be(loanApplication.RequestedAmount);
        result.Status.Should().Be(LoanApplicationStatusDtoEnum.Draft);
    }
}