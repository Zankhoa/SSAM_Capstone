using Microsoft.AspNetCore.Mvc;
using SSAM_Server.DTOs.Common;

namespace SSAM_Server.Common;

public static class ServiceResultExtensions
{
    public static IActionResult ToActionResult(this ServiceResult result, ControllerBase controller)
    {
        if (!result.IsSuccess)
        {
            return controller.StatusCode(result.StatusCode, BuildErrorResponse(result, controller));
        }

        return result.StatusCode switch
        {
            StatusCodes.Status204NoContent => controller.NoContent(),
            StatusCodes.Status202Accepted => controller.Accepted(),
            _ => controller.StatusCode(result.StatusCode)
        };
    }

    public static IActionResult ToActionResult<T>(this ServiceResult<T> result, ControllerBase controller)
    {
        if (!result.IsSuccess)
        {
            return controller.StatusCode(result.StatusCode, BuildErrorResponse(result, controller));
        }

        return controller.StatusCode(result.StatusCode, result.Data);
    }

    private static ErrorResponseDto BuildErrorResponse(ServiceResult result, ControllerBase controller) =>
        new(
            result.ErrorCode ?? "ERROR",
            result.ErrorMessage ?? "Request failed.",
            result.Errors,
            controller.HttpContext.TraceIdentifier,
            result.Metadata?.GetValueOrDefault("requiredPermission") as string,
            result.Metadata?.GetValueOrDefault("workflowIssues"),
            result.Metadata?.GetValueOrDefault("current"),
            result.Metadata?.GetValueOrDefault("unmetCriteria"));
}
