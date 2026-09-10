using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using LoanProcessing.Api.Tests.Contracts;
using LoanProcessing.Api.Tests.Factories;
using LoanProcessing.Application.LoanApplications.Queries;
using Moq;

namespace LoanProcessing.Api.Tests;

public class ExceptionHandlerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public ExceptionHandlerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _factory.ResetMocks();
    }

    [Fact]
    public async Task Pipeline_WhenHandlerThrowsUnexpectedException_Returns500WithProblemDetails()
    {
        // Arrange
        const string secretErrorMessage = "Super secret database connection string leaked";
        var applicationId = Guid.NewGuid();

        // Настраиваем моку так, чтобы она бросила неожиданное исключение
        _factory.LoanApplicationHandlerMock
            .Setup(handler => handler.GetLoanApplicationByIdAsync(
                It.Is<GetLoanApplicationByIdQuery>(q => q.LoanApplicationId == applicationId),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException(secretErrorMessage));

        using var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/loan-applications/{applicationId}");

        // Assert
        // 1. Проверяем статус
        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        
        // 2. Проверяем Content-Type
        response.Content.Headers.ContentType.Should().NotBeNull();
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");

        // 3. Десериализуем ответ в наш тестовый DTO
        var problemDetails = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        problemDetails.Should().NotBeNull();
        
        // 4. Проверяем наличие обязательных полей RFC 7807 и traceId
        problemDetails!.Status.Should().Be(500);
        problemDetails.Title.Should().NotBeNullOrWhiteSpace();
        problemDetails.TraceId.Should().NotBeNullOrWhiteSpace();
        
        // 5. КРИТИЧНО: Убеждаемся, что внутренние детали исключения не утекли клиенту
        problemDetails.Detail.Should().NotContain(secretErrorMessage);
        problemDetails.Title.Should().NotContain(secretErrorMessage);
    }
}