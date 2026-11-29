namespace SSAM_Server.Common;

public class ServiceResult
{
    public bool IsSuccess { get; set; }
    public int StatusCode { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public Dictionary<string, string[]>? Errors { get; set; }
    public Dictionary<string, object?>? Metadata { get; set; }

    public static ServiceResult Ok() => new() { IsSuccess = true, StatusCode = StatusCodes.Status200OK };
    public static ServiceResult Success() => Ok();
    public static ServiceResult NoContent() => new() { IsSuccess = true, StatusCode = StatusCodes.Status204NoContent };
    public static ServiceResult Accepted() => new() { IsSuccess = true, StatusCode = StatusCodes.Status202Accepted };

    public ServiceResult<T> Cast<T>() => ServiceResult<T>.FromError(this);

    public static ServiceResult Validation(Dictionary<string, string[]> errors, string message = "Data Validation Error") =>
        Failure(StatusCodes.Status400BadRequest, "VALIDATION_ERROR", message, errors);

    public static ServiceResult ValidationFailure(Dictionary<string, string[]> errors, string message = "Data Validation Error") =>
        Validation(errors, message);

    public static ServiceResult PermissionDenied(string requiredPermission, string? message = null) =>
        ForbiddenPermission(requiredPermission, message);

    public static ServiceResult BadRequest(string code, string message) =>
        Failure(StatusCodes.Status400BadRequest, code, message);

    public static ServiceResult Unauthorized(string message = "Unauthorized.") =>
        Failure(StatusCodes.Status401Unauthorized, "UNAUTHORIZED", message);

    public static ServiceResult Forbidden(string code, string message, string? requiredPermission = null) =>
        new()
        {
            IsSuccess = false,
            StatusCode = StatusCodes.Status403Forbidden,
            ErrorCode = code,
            ErrorMessage = message,
            Metadata = requiredPermission is null
                ? null
                : new Dictionary<string, object?> { ["requiredPermission"] = requiredPermission }
        };

    public static ServiceResult ForbiddenPermission(string requiredPermission, string? message = null) =>
        Forbidden(
            "FORBIDDEN",
            message ?? $"Bạn không có quyền thực hiện thao tác này. ({requiredPermission})",
            requiredPermission);

    public static ServiceResult NotFound(string message = "Not Found") =>
        Failure(StatusCodes.Status404NotFound, "NOT_FOUND", message);

    public static ServiceResult NotFound(string code, string message) =>
        Failure(StatusCodes.Status404NotFound, code, message);

    public static ServiceResult Conflict(string code, string message, Dictionary<string, string[]>? errors = null) =>
        Failure(StatusCodes.Status409Conflict, code, message, errors);

    public static ServiceResult Failure(int statusCode, string code, string message, Dictionary<string, string[]>? errors = null) =>
        new()
        {
            IsSuccess = false,
            StatusCode = statusCode,
            ErrorCode = code,
            ErrorMessage = message,
            Errors = errors
        };
}
