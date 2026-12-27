using System.Security.Claims;
using Oems.Api.Data;
using Oems.Api.Dtos;
using Oems.Api.Models;

namespace Oems.Api.Middleware;

/// <summary>
/// Gives every error the same JSON shape: { "error": "...", "details": [...] }.
/// Expected problems (ApiException) keep their status code. Unexpected exceptions are written to the
/// ErrorLog table (US-20) and the client only gets a generic 500 message, never a stack trace.
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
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
        catch (ApiException ex) when (!context.Response.HasStarted)
        {
            await WriteAsync(context, ex.StatusCode, new ErrorResponse { Error = ex.Message, Details = ex.Details });
        }
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            _logger.LogError(ex, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
            await SaveToErrorLogAsync(context, ex);
            await WriteAsync(context, StatusCodes.Status500InternalServerError,
                new ErrorResponse { Error = "An unexpected error occurred. Please try again later." });
        }
    }

    private static Task WriteAsync(HttpContext context, int status, ErrorResponse body)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(body);
    }

    private async Task SaveToErrorLogAsync(HttpContext context, Exception ex)
    {
        try
        {
            // A new scope gives a clean DbContext, in case the failed request left the old one in a bad state.
            using var scope = context.RequestServices.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OemsDbContext>();

            int? userId = int.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
            var message = $"{ex.GetType().Name}: {ex.Message}";

            db.ErrorLogs.Add(new ErrorLog
            {
                UserId = userId,
                Source = Truncate($"{context.Request.Method} {context.Request.Path}", 200),
                ErrorMessage = Truncate(message, 1000),
                StackTrace = ex.ToString(),
                OccurredAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }
        catch (Exception logEx)
        {
            // Logging must never hide the original problem.
            _logger.LogError(logEx, "Could not write to ErrorLog");
        }
    }

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..max];
}
