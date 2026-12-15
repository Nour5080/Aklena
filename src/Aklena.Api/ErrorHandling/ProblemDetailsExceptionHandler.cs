using Aklena.Application.Common;
using Aklena.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;

namespace Aklena.Api.ErrorHandling;

/// <summary>Turns the exceptions we throw on purpose into clear HTTP errors.</summary>
public class ProblemDetailsExceptionHandler(
    IProblemDetailsService problems,
    ILogger<ProblemDetailsExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        // The client left (closed the page, or React dev mode cancelled a request), so the query was
        // cancelled on purpose. Nobody is waiting for an answer: not an error, nothing to write.
        // 499 = "client closed request", only for the logs. Any other cancel stays a 500.
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
        {
            logger.LogDebug("The client cancelled {Method} {Path}.", context.Request.Method, context.Request.Path);
            context.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
            return true;
        }

        int? status = exception switch
        {
            DomainException => StatusCodes.Status400BadRequest,
            NotFoundException => StatusCodes.Status404NotFound,
            ForbiddenException => StatusCodes.Status403Forbidden,
            ConflictException => StatusCodes.Status409Conflict,
            StateConflictException => StatusCodes.Status409Conflict,
            UpstreamUnavailableException => StatusCodes.Status502BadGateway,
            BadHttpRequestException e => e.StatusCode, // from the server itself, e.g. 413: the body is too big (D-72)
            _ => null
        };

        // Unexpected error: ASP.NET Core logs it and sends a plain 500 without details.
        if (status is null)
            return false;

        if (exception is UpstreamUnavailableException)
            logger.LogWarning(exception, "An external service is unavailable.");

        context.Response.StatusCode = status.Value;
        await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = { Status = status, Detail = exception.Message }
        });
        return true;
    }
}
