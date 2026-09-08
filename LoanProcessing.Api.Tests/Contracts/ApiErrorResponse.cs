namespace LoanProcessing.Api.Tests.Contracts;

/// <summary>
/// Тестовый DTO для десериализации ответов с ошибками.
/// Адаптирован под стандартный ProblemDetails (RFC 7807) и ValidationProblemDetails,
/// но сохраняет обратную совместимость со старыми свойствами Code и Message.
/// </summary>
public sealed class ApiErrorResponse
{
    public string? Type { get; init; }
    public string? Title { get; init; }
    public int? Status { get; init; }
    public string? Detail { get; init; }
    public string? Instance { get; init; }
    
    // Для ошибок валидации модели ASP.NET Core (ValidationProblemDetails)
    public Dictionary<string, string[]>? Errors { get; init; }

    // Кастомные поля из ProblemDetails.Extensions.
    // ASP.NET Core сериализует их как обычные свойства на верхнем уровне JSON,
    // поэтому System.Text.Json просто смапит их напрямую по именам.
    public string? Code { get; init; }
    public string? TraceId { get; init; }

    // Обратная совместимость: тесты по-прежнему могут писать body.Message
    public string? Message => Detail;
}