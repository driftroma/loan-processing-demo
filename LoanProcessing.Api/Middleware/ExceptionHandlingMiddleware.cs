using Microsoft.AspNetCore.Mvc;

namespace LoanProcessing.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException)
            when (context.RequestAborted.IsCancellationRequested)
        {
            // Отмена запроса — не неожиданная серверная ошибка.
            // Факт отмены запишет RequestLoggingMiddleware.
            MarkRequestAsAborted(context);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Unhandled exception while processing {Method} {Path}. " +
                "ResponseStarted: {ResponseStarted}. TraceId: {TraceId}",
                context.Request.Method,
                context.Request.Path,
                context.Response.HasStarted,
                context.TraceIdentifier);

            if (context.Response.HasStarted)
            {
                // Заголовки уже отправлены: заменить ответ на ProblemDetails
                // нельзя. Пробрасываем исключение с исходным stack trace.
                throw;
            }

            try
            {
                await WriteProblemDetailsAsync(context);
            }
            catch (OperationCanceledException)
                when (context.RequestAborted.IsCancellationRequested)
            {
                // Клиент мог отключиться уже во время записи ответа об ошибке.
                // Исходная ошибка записана выше; отмену не логируем повторно.
                MarkRequestAsAborted(context);
            }
        }
    }

    private static void MarkRequestAsAborted(HttpContext context)
    {
        if (!context.Response.HasStarted)
        {
            context.Response.StatusCode =
                StatusCodes.Status499ClientClosedRequest;
        }

        // Не пытаемся записывать тело ответа отключившемуся клиенту.
    }

    private static async Task WriteProblemDetailsAsync(
        HttpContext context)
    {
        // Удаляем ранее подготовленные заголовки и статус.
        // Этот метод вызывается только до начала отправки ответа.
        context.Response.Clear();

        context.Response.StatusCode =
            StatusCodes.Status500InternalServerError;

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "An unexpected error occurred.",
            Type = "https://tools.ietf.org/html/rfc9110#section-15.6.1",
            Detail = "Please contact support with the trace identifier.",
            Instance = context.Request.Path.Value
        };

        problemDetails.Extensions["traceId"] =
            context.TraceIdentifier;

        await context.Response.WriteAsJsonAsync(
            problemDetails,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: context.RequestAborted);
    }
}