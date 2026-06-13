using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using FluentAssertions.Extensions;
using LoanProcessing.Bootstrap.Contracts.LoanApplications;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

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

        var borrowerId = Guid.NewGuid();

        var request = new CreateLoanApplicationRequest(
            BorrowerId: borrowerId,
            TermMonths: 12,
            RequestedAmount: 1000m,
            CreatedAt: new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc));

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/loan-applications",
            request);

        // Assert HTTP
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var createdResponse = await response.Content
            .ReadFromJsonAsync<CreateLoanApplicationResponse>();

        createdResponse.Should().NotBeNull();
        createdResponse!.Id.Should().NotBeEmpty();

        // Assert database
        using var scope = _factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<LoanProcessingDbContext>();

        var savedApplication = await dbContext.Set<LoanApplication>()
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == createdResponse.Id);

        savedApplication.Should().NotBeNull();

        savedApplication!.Id.Should().Be(createdResponse.Id);
        savedApplication.BorrowerId.Should().Be(request.BorrowerId);
        savedApplication.TermMonths.Should().Be(request.TermMonths);
        savedApplication.RequestedAmount.Should().Be(request.RequestedAmount);
        savedApplication.Status.Should().Be(LoanApplicationStatus.Draft);
    }
}