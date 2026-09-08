using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using LoanProcessing.Api.Contracts.LoanApplications;
using LoanProcessing.Api.Contracts.LoanApplications.Enums;
using LoanProcessing.Api.Responses;
using LoanProcessing.Api.Tests.Contracts;
using LoanProcessing.Api.Tests.Factories;
using LoanProcessing.Application.Common;
using LoanProcessing.Application.LoanApplications.Commands;
using LoanProcessing.Application.LoanApplications.Dtos;
using LoanProcessing.Application.LoanApplications.Enums;
using LoanProcessing.Application.LoanApplications.Queries;
using LoanProcessing.Common;
using Moq;

namespace LoanProcessing.Api.Tests;

public class LoanApplicationsControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public LoanApplicationsControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _factory.ResetMocks();
    }

    [Fact]
    public async Task GetById_WhenApplicationExists_Returns200WithApplication()
    {
        // Arrange
        var applicationId = Guid.NewGuid();
        var borrowerId = Guid.NewGuid();

        var applicationDto = new LoanApplicationDetailDto(
            Id: applicationId,
            BorrowerId: borrowerId,
            TermMonths: 12,
            RequestedAmount: 100_000m,
            CreatedAt: new DateTimeOffset(
                2026, 7, 30, 10, 0, 0, TimeSpan.Zero),
            SubmittedAt: null,
            ApprovedAt: null,
            RejectedAt: null,
            RejectionReason: null,
            Status: LoanApplicationStatusDto.Draft,
            Version: 1);

        _factory.LoanApplicationHandlerMock
            .Setup(handler => handler.GetLoanApplicationByIdAsync(
                It.Is<GetLoanApplicationByIdQuery>(
                    query => query.LoanApplicationId == applicationId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result<LoanApplicationDetailDto>.Success(applicationDto));

        using var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync(
            $"/api/loan-applications/{applicationId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content
            .ReadFromJsonAsync<LoanApplicationDetailResponse>(TestJson.Options);

        body.Should().NotBeNull();
        body!.Id.Should().Be(applicationId);
        body.BorrowerId.Should().Be(borrowerId);
        body.TermMonths.Should().Be(12);
        body.RequestedAmount.Should().Be(100_000m);
        body.Status.Should().Be(LoanApplicationStatusResponse.Draft);
        body.CreatedAt.Should().Be(applicationDto.CreatedAt);
        body.Version.Should().Be(applicationDto.Version);

        _factory.LoanApplicationHandlerMock.Verify(
            handler => handler.GetLoanApplicationByIdAsync(
                It.Is<GetLoanApplicationByIdQuery>(
                    query => query.LoanApplicationId == applicationId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
    
    [Fact]
    public async Task GetById_WhenApplicationDoesNotExist_Returns404()
    {
        // Arrange
        var applicationId = Guid.NewGuid();

        _factory.LoanApplicationHandlerMock
            .Setup(handler => handler.GetLoanApplicationByIdAsync(
                It.Is<GetLoanApplicationByIdQuery>(
                    query => query.LoanApplicationId == applicationId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result<LoanApplicationDetailDto>.Failed(
                    NotFoundErrors.LoanApplicationNotFound));

        using var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync(
            $"/api/loan-applications/{applicationId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        _factory.LoanApplicationHandlerMock.VerifyAll();
    }
    
    [Fact]
    public async Task GetAll_WhenHandlerReturnsPage_Returns200WithPagedResponse()
    {
        // Arrange
        var firstId = Guid.NewGuid();
        var secondId = Guid.NewGuid();

        var items = new List<LoanApplicationListItemDto>
        {
            new(
                Id: firstId,
                BorrowerId: Guid.NewGuid(),
                TermMonths: 12,
                RequestedAmount: 100_000m,
                CreatedAt: new DateTimeOffset(
                    2026, 7, 30, 10, 0, 0, TimeSpan.Zero),
                Status: LoanApplicationStatusDto.Draft),

            new(
                Id: secondId,
                BorrowerId: Guid.NewGuid(),
                TermMonths: 24,
                RequestedAmount: 200_000m,
                CreatedAt: new DateTimeOffset(
                    2026, 7, 29, 10, 0, 0, TimeSpan.Zero),
                Status: LoanApplicationStatusDto.Submitted)
        };

        var pagedResult =
            new PagedResult<LoanApplicationListItemDto>(
                Items: items,
                PageNumber: 2,
                PageSize: 10,
                TotalCount: 27);

        _factory.LoanApplicationHandlerMock
            .Setup(handler => handler.GetLoanApplicationsAsync(
                It.Is<GetAllLoanApplicationsQuery>(query =>
                    query.PageNumber == 2 &&
                    query.PageSize == 10),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result<PagedResult<LoanApplicationListItemDto>>
                    .Success(pagedResult));

        using var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync(
            "/api/loan-applications?pageNumber=2&pageSize=10");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<
            PagedResponse<LoanApplicationListItemResponse>>(TestJson.Options);

        body.Should().NotBeNull();
        body!.PageNumber.Should().Be(2);
        body.PageSize.Should().Be(10);
        body.TotalCount.Should().Be(27);
        body.Items.Select(item => item.Id)
            .Should()
            .Equal(firstId, secondId);
        body.Items.Should().SatisfyRespectively(
            first => first.CreatedAt.Should().Be(items[0].CreatedAt),
            second => second.CreatedAt.Should().Be(items[1].CreatedAt));
        
        _factory.LoanApplicationHandlerMock.VerifyAll();
    }
    
    [Fact]
    public async Task Create_WhenHandlerReturnsValidationError_Returns400()
    {
        // Arrange
        var request = new CreateLoanApplicationRequest(
            BorrowerId: Guid.NewGuid(),
            TermMonths: -1,
            RequestedAmount: 1_000m,
            IdempotencyKey: "request-123");

        _factory.LoanApplicationHandlerMock
            .Setup(handler => handler.CreateAsync(
                It.IsAny<CreateLoanApplicationCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result<Guid>.Failed(
                    LoanApplicationErrors.TermMonthInvalid));

        using var client = _factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/loan-applications",
            request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        _factory.LoanApplicationHandlerMock.Verify(
            handler => handler.CreateAsync(
                It.Is<CreateLoanApplicationCommand>(
                    command => command.TermMonths == -1),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
    
    [Fact]
    public async Task Create_WhenHandlerReturnsSuccess_Returns201()
    {
        // Arrange
        var applicationId = Guid.NewGuid();

        var request = new CreateLoanApplicationRequest(
            BorrowerId: Guid.NewGuid(),
            TermMonths: 12,
            RequestedAmount: 120_000m,
            IdempotencyKey: "request-123");

        _factory.LoanApplicationHandlerMock
            .Setup(handler => handler.CreateAsync(
                It.Is<CreateLoanApplicationCommand>(command =>
                    command.BorrowerId == request.BorrowerId &&
                    command.TermMonths == request.TermMonths &&
                    command.RequestedAmount == request.RequestedAmount &&
                    command.IdempotencyKey == request.IdempotencyKey),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Guid>.Success(applicationId));

        using var client = _factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/loan-applications",
            request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var body = await response.Content
            .ReadFromJsonAsync<CreateLoanApplicationResponse>();

        body.Should().NotBeNull();
        body!.Id.Should().Be(applicationId);

        response.Headers.Location.Should().NotBeNull();
        response.Headers.Location!.ToString()
            .Should().Contain(applicationId.ToString());

        _factory.LoanApplicationHandlerMock.VerifyAll();
    }
    
    [Fact]
    public async Task Create_WhenHandlerReturnsValidationError_ReturnsErrorCode()
    {
        // Arrange
        var request = new CreateLoanApplicationRequest(
            BorrowerId: Guid.NewGuid(),
            TermMonths: -1,
            RequestedAmount: 1_000m,
            IdempotencyKey: "request-123");

        var expectedError = LoanApplicationErrors.TermMonthInvalid;

        _factory.LoanApplicationHandlerMock
            .Setup(handler => handler.CreateAsync(
                It.IsAny<CreateLoanApplicationCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Guid>.Failed(expectedError));

        using var client = _factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/loan-applications",
            request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var error = await response.Content
            .ReadFromJsonAsync<ApiErrorResponse>();

        error.Should().NotBeNull();
        error!.Code.Should().Be(expectedError.Code);
        error.Message.Should().Be(expectedError.Message);

        _factory.LoanApplicationHandlerMock.VerifyAll();
    }
    
    [Fact]
    public async Task Submit_WhenHandlerReturnsSuccess_Returns204()
    {
        // Arrange
        var applicationId = Guid.NewGuid();

        _factory.LoanApplicationHandlerMock
            .Setup(handler => handler.SubmitAsync(
                It.Is<SubmitLoanApplicationCommand>(
                    command =>
                        command.LoanApplicationId == applicationId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        using var client = _factory.CreateClient();

        // Act
        var response = await client.PostAsync(
            $"/api/loan-applications/{applicationId}/submit",
            content: null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var content = await response.Content.ReadAsStringAsync();
        content.Should().BeEmpty();

        _factory.LoanApplicationHandlerMock.VerifyAll();
    }
    
    [Fact]
    public async Task Submit_WhenHandlerReturnsConflict_Returns409()
    {
        // Arrange
        var applicationId = Guid.NewGuid();

        _factory.LoanApplicationHandlerMock
            .Setup(handler => handler.SubmitAsync(
                It.Is<SubmitLoanApplicationCommand>(
                    command =>
                        command.LoanApplicationId == applicationId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Failed(
                    LoanApplicationErrors.CannotSubmitNotDraft));

        using var client = _factory.CreateClient();

        // Act
        var response = await client.PostAsync(
            $"/api/loan-applications/{applicationId}/submit",
            content: null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        _factory.LoanApplicationHandlerMock.VerifyAll();
    }
    
}