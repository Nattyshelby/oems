namespace Oems.Api.Middleware;

/// <summary>
/// Thrown by services for expected problems (not found, conflict, rule violated).
/// ExceptionHandlingMiddleware turns it into a response with the same status code and error body.
/// </summary>
public class ApiException : Exception
{
    public int StatusCode { get; }
    public List<string>? Details { get; }

    public ApiException(int statusCode, string message, List<string>? details = null) : base(message)
    {
        StatusCode = statusCode;
        Details = details;
    }
}
