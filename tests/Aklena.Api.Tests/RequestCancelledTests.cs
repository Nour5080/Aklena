using Aklena.Api.ErrorHandling;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace Aklena.Api.Tests;

/// <summary>
/// When the browser cancels a request (page left, React dev mode running effects twice), the query is
/// cancelled too. That is normal and must not show up as a server error.
/// </summary>
public class RequestCancelledTests
{
    [Fact]
    public async Task ClientCancelled_IsHandledWithoutAnError()
    {
        var problems = new FakeProblemDetails();
        var context = new DefaultHttpContext { RequestAborted = new CancellationToken(canceled: true) };

        var handled = await Handler(problems).TryHandleAsync(context, new TaskCanceledException(), default);

        Assert.True(handled);
        Assert.Equal(499, context.Response.StatusCode);
        Assert.False(problems.Written);
    }

    [Fact]
    public async Task CancelledButClientStillWaiting_StaysA500()
    {
        // e.g. a timeout inside the server: the client is still there and gets the normal 500.
        var context = new DefaultHttpContext { RequestAborted = CancellationToken.None };

        var handled = await Handler(new FakeProblemDetails()).TryHandleAsync(context, new TaskCanceledException(), default);

        Assert.False(handled);
    }

    private static ProblemDetailsExceptionHandler Handler(IProblemDetailsService problems) =>
        new(problems, NullLogger<ProblemDetailsExceptionHandler>.Instance);

    private sealed class FakeProblemDetails : IProblemDetailsService
    {
        public bool Written { get; private set; }

        public ValueTask WriteAsync(ProblemDetailsContext context)
        {
            Written = true;
            return ValueTask.CompletedTask;
        }

        public ValueTask<bool> TryWriteAsync(ProblemDetailsContext context)
        {
            Written = true;
            return ValueTask.FromResult(true);
        }
    }
}
