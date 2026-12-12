using Aklena.Application.Common;
using Aklena.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aklena.Api.Tests.Infrastructure;

/// <summary>Exists only in the tests, to trigger each kind of error through the real pipeline.</summary>
[ApiController]
[Route("test-errors")]
public class ErrorsController : ControllerBase
{
    [HttpGet("domain")]
    public IActionResult Domain() => throw new DomainException("A rule was broken.");

    [HttpGet("not-found")]
    public IActionResult Missing() => throw new NotFoundException("Dish not found.");

    [HttpGet("conflict")]
    public IActionResult Clash() => throw new ConflictException("Someone else changed it first.");

    [HttpGet("upstream")]
    public IActionResult Upstream() => throw new UpstreamUnavailableException(
        "TheMealDB is not available.", new HttpRequestException("secret-host refused"));

    [HttpGet("unhandled")]
    public IActionResult Unhandled() => throw new InvalidOperationException("secret-connection-string");

    [Authorize(Roles = "Admin")]
    [HttpGet("admin-only")]
    public IActionResult AdminOnly() => NoContent();
}
