using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using LoanProcessing.Bootstrap.Common;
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
    [Fact]
    public async Task GetAll_ShouldReturn200_WithPagedResponse()
    {
        // Arrange
        _factory.Clear();

        var firstApplicationResult = LoanApplication.Create(
            borrowerId: Guid.NewGuid(),
            termMonths: 12,
            requestedAmount: 1000m,
            createdAt: new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc));

        var secondApplicationResult = LoanApplication.Create(
            borrowerId: Guid.NewGuid(),
            termMonths: 24,
            requestedAmount: 2000m,
            createdAt: new DateTime(2026, 1, 2, 10, 0, 0, DateTimeKind.Utc));

        firstApplicationResult.IsSuccess.Should().BeTrue();
        secondApplicationResult.IsSuccess.Should().BeTrue();

        var firstApplication = firstApplicationResult.Value!;
        var secondApplication = secondApplicationResult.Value!;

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
    public async Task Submit_ShouldReturn204_AndChangeStatus_WhenApplicationExists()
    {
        // Arrange
        _factory.Clear();
        var createDate = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var createResult = LoanApplication.Create(
            borrowerId: Guid.NewGuid(),
            termMonths: 12,
            requestedAmount: 1000m,
            createdAt: createDate );

        createResult.IsSuccess.Should().BeTrue();
        var loanApplication = createResult.Value!;
        _factory.AddLoanApplication(loanApplication);

        var client = _factory.CreateClient();

        // Act
        var submitCommand = new SubmitLoanApplicationRequest(createDate.AddDays(1));
        var submitResponse = await client.PostAsJsonAsync($"/api/loan-applications/{loanApplication.Id}/submit",submitCommand);
        submitResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var getByIsResponse = await client.GetAsync($"/api/loan-applications/{loanApplication.Id}");
        getByIsResponse.EnsureSuccessStatusCode();
        var result = await getByIsResponse.Content.ReadFromJsonAsync<LoanApplicationListItemResponse>();
        // Assert
        
        result.Should().NotBeNull();
        result!.Id.Should().Be(loanApplication.Id);
        result.BorrowerId.Should().Be(loanApplication.BorrowerId);
        result.TermMonths.Should().Be(loanApplication.TermMonths);
        result.RequestedAmount.Should().Be(loanApplication.RequestedAmount);
        result.Status.Should().Be(LoanApplicationStatusDtoEnum.Submitted);
    }
    
    [Fact]
    public async Task Approve_ShouldReturn204_AndChangeStatus_WhenApplicationSubmitted()
    {
        // Arrange
        _factory.Clear();
        var createDate = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var submitDate = createDate.AddDays(1);
        var approveDate = submitDate.AddDays(1);
        var createResult = LoanApplication.Create(
            borrowerId: Guid.NewGuid(),
            termMonths: 12,
            requestedAmount: 1000m,
            createdAt: createDate );

        createResult.IsSuccess.Should().BeTrue();
        var loanApplication = createResult.Value!;
        loanApplication.Submit(submitDate);
        _factory.AddLoanApplication(loanApplication);

        var client = _factory.CreateClient();

        // Act
        var approveCommand = new ApproveLoanApplicationRequest(approveDate);
        var approveResponse = await client.PostAsJsonAsync($"/api/loan-applications/{loanApplication.Id}/approve",approveCommand);
        approveResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var getByIsResponse = await client.GetAsync($"/api/loan-applications/{loanApplication.Id}");
        getByIsResponse.EnsureSuccessStatusCode();
        var result = await getByIsResponse.Content.ReadFromJsonAsync<LoanApplicationListItemResponse>();
        // Assert
        
        result.Should().NotBeNull();
        result!.Id.Should().Be(loanApplication.Id);
        result.BorrowerId.Should().Be(loanApplication.BorrowerId);
        result.TermMonths.Should().Be(loanApplication.TermMonths);
        result.RequestedAmount.Should().Be(loanApplication.RequestedAmount);
        result.Status.Should().Be(LoanApplicationStatusDtoEnum.Approved);
    }
}