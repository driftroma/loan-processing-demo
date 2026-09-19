using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using LoanProcessing.Api.Contracts.LoanContracts;
using LoanProcessing.Api.Tests.Contracts;
using LoanProcessing.Api.Tests.Factories;
using LoanProcessing.Application.Common;
using LoanProcessing.Application.LoanContracts;
using LoanProcessing.Application.LoanContracts.Commands;
using LoanProcessing.Common;
using LoanProcessing.Testing.Common;
using Moq;

namespace LoanProcessing.Api.Tests;

public class LoanContractsControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public LoanContractsControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _factory.ResetMocks();
    }
    
    public static TheoryData<AppError, HttpStatusCode>
        CreateContractErrors => new()
    {
        {
            NotFoundErrors.LoanApplicationNotFound,
            HttpStatusCode.NotFound
        },
        {
            LoanErrors.LoanApplicationApprovedAtMissing,
            HttpStatusCode.BadRequest
        },
        {
            LoanErrors.LoanContractAlreadyExists,
            HttpStatusCode.Conflict
        }
    };

    [Theory]
    [MemberData(nameof(CreateContractErrors))]
    public async Task CreateContract_WhenHandlerReturnsError_ReturnsExpectedStatus(
        AppError error,
        HttpStatusCode expectedStatus)
    {
        // Arrange
        var request = new CreateLoanContractRequest(
            LoanApplicationId: Guid.NewGuid(),
            StartDate: new DateOnly(2026, 8, 1));

        _factory.LoanContractHandlerMock
            .Setup(handler => handler.CreateFromApplicationAsync(
                It.Is<CreateLoanContractCommand>(command =>
                    command.LoanApplicationId ==
                    request.LoanApplicationId &&
                    command.StartDate == request.StartDate),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Guid>.Failed(error));

        using var client = _factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/loan-contracts",
            request);

        // Assert
        response.StatusCode.Should().Be(expectedStatus);

        var body = await response.Content
            .ReadFromJsonAsync<ApiErrorResponse>();

        body.Should().NotBeNull();
        body!.Code.Should().Be(error.Code);
        body.Message.Should().Be(error.Message);

        _factory.LoanContractHandlerMock.VerifyAll();
    }
    
    
    [Fact]
    public async Task CreateContract_WhenHandlerReturnsSuccess_Returns201()
    {
        // Arrange
        var applicationId = Guid.NewGuid();
        var contractId = Guid.NewGuid();
        var startDate = new DateOnly(2026, 8, 1);

        var request = new CreateLoanContractRequest(
            LoanApplicationId: applicationId,
            StartDate: startDate);

        _factory.LoanContractHandlerMock
            .Setup(handler => handler.CreateFromApplicationAsync(
                It.Is<CreateLoanContractCommand>(command =>
                    command.LoanApplicationId == applicationId &&
                    command.StartDate == startDate),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Guid>.Success(contractId));

        using var client = _factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/loan-contracts",
            request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var body = await response.Content
            .ReadFromJsonAsync<CreateLoanContractResponse>();

        body.Should().NotBeNull();
        body!.Id.Should().Be(contractId);

        response.Headers.Location.Should().NotBeNull();
        response.Headers.Location!.ToString()
            .Should().Contain(contractId.ToString());

        _factory.LoanContractHandlerMock.VerifyAll();
    }
    
    [Fact]
    public async Task RegisterPayment_WhenConcurrencyConflictOccurs_Returns409()
    {
        // Arrange
        var contractId = Guid.NewGuid();
        var idempotencyToken = "abc";
        var request = new RegisterPaymentRequest(
            EffectiveDate: TestDates.PaymentEffectiveDate,
            Amount: 1_000m,
            idempotencyToken);
        
    

        _factory.LoanContractHandlerMock
            .Setup(x => x.RegisterPaymentAsync(
                It.Is<RegisterPaymentCommand>(command =>
                    command.LoanContractId == contractId &&
                    command.EffectiveDate == request.EffectiveDate &&
                    command.Amount == request.Amount),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result<Guid>.Failed(
                    LoanErrors.LoanContractConcurrencyConflict));

        using var client = _factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync(
            $"/api/loan-contracts/{contractId}/payments",
            request);

        // Assert
        response.StatusCode
            .Should()
            .Be(HttpStatusCode.Conflict);

        var error = await response.Content
            .ReadFromJsonAsync<ApiErrorResponse>();

        error.Should().NotBeNull();

        error!.Code.Should().Be(
            LoanErrors.LoanContractConcurrencyConflict.Code);

        error.Message.Should().Be(
            LoanErrors.LoanContractConcurrencyConflict.Message);

        _factory.LoanContractHandlerMock.VerifyAll();
    }
}