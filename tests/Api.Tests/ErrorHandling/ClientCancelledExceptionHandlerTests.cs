using Api.ErrorHandling;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace Api.Tests.ErrorHandling;

public sealed class ClientCancelledExceptionHandlerTests
{
    private readonly ClientCancelledExceptionHandler handler = new(NullLogger<ClientCancelledExceptionHandler>.Instance);

    private static DefaultHttpContext Context(bool clientDisconnected)
    {
        var context = new DefaultHttpContext();
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.RequestAborted = new CancellationToken(canceled: clientDisconnected);
        return context;
    }

    // SqlClient reports a cancelled query as a general exception, not as OperationCanceledException.
    [Fact]
    public async Task ClientDisconnected_AnyException_IsHandledAs499()
    {
        var context = Context(clientDisconnected: true);

        var handled = await handler.TryHandleAsync(context, new InvalidOperationException("Operation cancelled by user."), CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status499ClientClosedRequest, context.Response.StatusCode);
    }

    [Fact]
    public async Task ClientConnected_IsLeftToTheDefaultErrorHandling()
    {
        var context = Context(clientDisconnected: false);

        var handled = await handler.TryHandleAsync(context, new InvalidOperationException("A real failure."), CancellationToken.None);

        Assert.False(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
    }
}
