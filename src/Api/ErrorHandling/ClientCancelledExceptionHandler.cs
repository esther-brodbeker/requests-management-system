using Microsoft.AspNetCore.Diagnostics;

namespace Api.ErrorHandling;

// Handles any exception thrown after the client closed the connection (a new search, leaving the page).
// The built-in handler recognizes only OperationCanceledException. SqlClient may instead throw a
// SqlException ("Operation cancelled by user"), for example when a query is cancelled while it waits for memory.
// Once the client is gone, the exception is a result of the cancellation, not a server error:
// the response is 499 and the log has an Information line instead of an error with a stack trace.
public sealed class ClientCancelledExceptionHandler(ILogger<ClientCancelledExceptionHandler> logger) : IExceptionHandler
{
    public ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (!httpContext.RequestAborted.IsCancellationRequested)
        {
            // The client is still connected: a real error, logged and answered with 500 as before.
            return ValueTask.FromResult(false);
        }

        logger.LogInformation("Request cancelled by the client ({ExceptionType})", exception.GetType().Name);
        httpContext.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
        return ValueTask.FromResult(true);
    }
}
