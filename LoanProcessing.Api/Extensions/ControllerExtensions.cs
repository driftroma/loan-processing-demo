using LoanProcessing.Common;
using Microsoft.AspNetCore.Mvc;

namespace LoanProcessing.Api.Extensions;

public static class ControllerExtensions
{
    public static IActionResult ToActionResult(this ControllerBase controller, AppError error)
    {
        var response = new
        {
            code = error.Code,
            message = error.Message
        };

        return error.Type switch
        {
            ErrorType.NotFound => controller.NotFound(response),
            ErrorType.Conflict => controller.Conflict(response),
            ErrorType.Validation => controller.BadRequest(response),
            _ => controller.StatusCode(StatusCodes.Status500InternalServerError, response)
        };
    }
}