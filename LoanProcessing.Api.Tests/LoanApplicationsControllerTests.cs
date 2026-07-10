using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using LoanProcessing.Api.Contracts.LoanApplications;
using LoanProcessing.Api.Contracts.LoanApplications.Enums;
using LoanProcessing.Api.Responses;
using LoanProcessing.Api.Tests.Helper;
using LoanProcessing.Common;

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

        var loanApplication = ApplicationHelper.CreateDraftApplication();
        _factory.AddLoanApplication(loanApplication);

        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/loan-applications/{loanApplication.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<LoanApplicationDetailResponse>();

        result.Should().NotBeNull();
        result!.Id.Should().Be(loanApplication.Id);
        result.BorrowerId.Should().Be(loanApplication.BorrowerId);
        result.TermMonths.Should().Be(loanApplication.TermMonths);
        result.RequestedAmount.Should().Be(loanApplication.RequestedAmount);
        result.Status.Should().Be(LoanApplicationStatusResponse.Draft);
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
            CreatedAt: DateTime.UtcNow,
            "abc");

        var client = _factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/loan-applications",
            createRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
    
    [Fact]
    public async Task GetAll_ShouldReturn200_WithPagedResponse()
    {
        // Arrange
        _factory.Clear();
        
        var createdAtFirst = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var createdAtSecond = createdAtFirst.AddDays(1);


        var firstApplication = ApplicationHelper.CreateDraftApplication(createdAtFirst);
        var secondApplication = ApplicationHelper.CreateDraftApplication(createdAtSecond,12,2000m);

        _factory.AddLoanApplication(firstApplication);
        _factory.AddLoanApplication(secondApplication);

        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync(
            "/api/loan-applications?pageNumber=1&pageSize=10");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content
            .ReadFromJsonAsync<PagedResponse<LoanApplicationListItemResponse>>();

        result.Should().NotBeNull();

        result!.Items.Should().HaveCount(2);
        result.PageNumber.Should().Be(1);
        result.PageSize.Should().Be(10);
        result.TotalCount.Should().Be(2);

        result.Items.Select(x => x.Id)
            .Should()
            .Contain(new[]
            {
                firstApplication.Id,
                secondApplication.Id
            });
    }
    
    [Fact]
    public async Task Create_ShouldReturn201_WhenRequestValid()
    {
        // Arrange
        _factory.Clear();

        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

        var createRequest = new CreateLoanApplicationRequest(
            BorrowerId: Guid.NewGuid(),
            TermMonths: 12,
            RequestedAmount: 1200m,
            CreatedAt: createdAt,
            "abc");

        var client = _factory.CreateClient();

        // Act
        var createResponse = await client.PostAsJsonAsync(
            "/api/loan-applications",
            createRequest);

        // Assert create
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var created = await createResponse.Content
            .ReadFromJsonAsync<CreateLoanApplicationResponse>();

        created.Should().NotBeNull();
        created!.Id.Should().NotBeEmpty();

        // Act get
        var getResponse = await client.GetAsync(
            $"/api/loan-applications/{created.Id}");

        // Assert get
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var loaded = await getResponse.Content
            .ReadFromJsonAsync<LoanApplicationDetailResponse>();

        loaded.Should().NotBeNull();
        loaded!.Id.Should().Be(created.Id);
        loaded.BorrowerId.Should().Be(createRequest.BorrowerId);
        loaded.TermMonths.Should().Be(createRequest.TermMonths);
        loaded.RequestedAmount.Should().Be(createRequest.RequestedAmount);
        loaded.CreatedAt.Should().Be(createRequest.CreatedAt);
        loaded.Status.Should().Be(LoanApplicationStatusResponse.Draft);
    }
    
    [Fact]
    public async Task Submit_ShouldReturn204_WhenHandlerReturnsSuccess()
    {
        // Arrange
        _factory.Clear();

        _factory.SetSubmitResult(Result.Success());

        var client = _factory.CreateClient();

        var loanApplicationId = Guid.NewGuid();

        var submitRequest = new SubmitLoanApplicationRequest(
            SubmittedAt: new DateTime(2026, 1, 2, 10, 0, 0, DateTimeKind.Utc));

        // Act
        var response = await client.PostAsJsonAsync(
            $"/api/loan-applications/{loanApplicationId}/submit",
            submitRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
    
}