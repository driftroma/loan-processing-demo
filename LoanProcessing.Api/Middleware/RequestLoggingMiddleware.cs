using System.Diagnostics;

namespace LoanProcessing.Api.Middleware;

public sealed class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(
        RequestDelegate next,
        ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var pipelineFailed = false;

        // Не логируем QueryString, тело запроса или заголовки.
        _logger.LogInformation(
            "Incoming {Method} {Path}. TraceId: {TraceId}",
            context.Request.Method,
            context.Request.Path,
            context.TraceIdentifier);

        try
        {
            await _next(context);
        }
        catch
        {
            // Исключение вышло за пределы внутреннего обработчика:
            // например, ошибка произошла после начала отправки ответа.
            pipelineFailed = true;

            throw;
        }
        finally
        {
            stopwatch.Stop();

            if (context.RequestAborted.IsCancellationRequested)
            {
                _logger.LogDebug(
                    "Request {Method} {Path} was aborted after " +
                    "{ElapsedMs}ms. TraceId: {TraceId}",
                    context.Request.Method,
                    context.Request.Path,
                    stopwatch.ElapsedMilliseconds,
                    context.TraceIdentifier);
            }
            else if (pipelineFailed)
            {
                // Не пишем «Completed ... 200»: текущий статус
                // не доказывает успешного завершения ответа.
                // Сам exception здесь повторно не логируем.
                _logger.LogWarning(
                    "Request {Method} {Path} terminated with an " +
                    "unhandled exception after {ElapsedMs}ms. " +
                    "ResponseStarted: {ResponseStarted}. TraceId: {TraceId}",
                    context.Request.Method,
                    context.Request.Path,
                    stopwatch.ElapsedMilliseconds,
                    context.Response.HasStarted,
                    context.TraceIdentifier);
            }
            else
            {
                _logger.LogInformation(
                    "Completed {Method} {Path} with status {StatusCode} " +
                    "in {ElapsedMs}ms. TraceId: {TraceId}",
                    context.Request.Method,
                    context.Request.Path,
                    context.Response.StatusCode,
                    stopwatch.ElapsedMilliseconds,
                    context.TraceIdentifier);
            }
        }
    }
}