using LoanProcessing.Common;
using Microsoft.AspNetCore.Mvc;

namespace LoanProcessing.Api.Extensions;

public static class ControllerExtensions
{
    public static IActionResult ToProblemDetailsResult(
        this ControllerBase controller,
        AppError error)
    {
        var httpContext = controller.HttpContext;
        var statusCode = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound  => StatusCodes.Status404NotFound,
            ErrorType.Conflict  => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError
        };

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = error.Type switch
            {
                ErrorType.Validation => "Validation error",
                ErrorType.NotFound   => "Resource not found",
                ErrorType.Conflict   => "Conflict",
                _ => "Internal server error"
            },
            Detail = error.Message,
            Type = $"https://httpstatuses.com/{statusCode}",
            Instance = httpContext.Request.Path
        };

        // Кастомное поле code в extensions
        problemDetails.Extensions["code"] = error.Code;
        problemDetails.Extensions["traceId"] = httpContext.TraceIdentifier;

        return new ObjectResult(problemDetails)
        {
            StatusCode = statusCode,
            ContentTypes = { "application/problem+json" }
        };
    }
}