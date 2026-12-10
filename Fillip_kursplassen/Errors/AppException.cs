namespace Fillip_kursplassen.Errors;

/// <summary>
/// Expected errors thrown by the service layer. The service doesn't know about HTTP;
/// GlobalExceptionHandler turns these into ProblemDetails responses with the right status code.
/// </summary>
public abstract class AppException(int statusCode, string title, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string Title { get; } = title;
}

public class ConflictException(string message) : AppException(StatusCodes.Status409Conflict, "Conflict", message);

public class NotFoundException(string message) : AppException(StatusCodes.Status404NotFound, "Not Found", message);

public class ForbiddenException(string message) : AppException(StatusCodes.Status403Forbidden, "Forbidden", message);

public class UnauthorizedException(string message) : AppException(StatusCodes.Status401Unauthorized, "Unauthorized", message);
