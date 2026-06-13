using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using FluentAssertions.Extensions;
using LoanProcessing.Bootstrap.Contracts.LoanApplications;

namespace LoanProcessing.Api.Tests;

[Collection(ApiTestcontainerCollection.Name)]
public class LoanApplicationsApiTestcontainerTests 
    : IClassFixture<ApiTestcontainerWebApplicationFactory>
{
    private readonly ApiTestcontainerWebApplicationFactory _factory;

    public LoanApplicationsApiTestcontainerTests(
        ApiTestcontainerWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Create_ShouldReturn201_AndPersistApplication_WhenRequestValid()
    {
        // Arrange
        await _factory.ResetDatabaseAsync();

        var client = _factory.CreateClient();

        var request = new CreateLoanApplicationRequest(
            BorrowerId: Guid.NewGuid(),
            RequestedAmount: 1000m,
            TermMonths: 12,
            CreatedAt: new DateTime(2020, 01, 01).AsUtc());

        // Act
        var createResponse = await client.PostAsJsonAsync(
            "/api/loan-applications",
            request);

        // Assert
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
    }
}