using Aklena.Application.Common;
using Aklena.Application.Content;
using Aklena.Application.Content.Dtos;
using Aklena.Domain.Content;
using Aklena.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aklena.Api.Controllers;

[ApiController]
[Route("api/admin/methods")]
[Authorize(Roles = Roles.Admin)]
public class AdminPreparationMethodsController(PreparationMethodService methods) : ControllerBase
{
    /// <summary>Oldest first, so nothing waits forever.</summary>
    [HttpGet]
    public Task<PagedResult<AdminMethodDto>> List(
        MethodStatus? status, int page = 1, int pageSize = Paging.DefaultPageSize, CancellationToken ct = default) =>
        methods.ListForAdminAsync(status, page, pageSize, ct);

    [HttpPost("{id:guid}/publish")]
    public async Task<IActionResult> Publish(Guid id, CancellationToken ct)
    {
        await methods.PublishAsync(id, ct);
        return NoContent();
    }

    /// <summary>Also hides a published method.</summary>
    [HttpPost("{id:guid}/reject")]
    public async Task<IActionResult> Reject(Guid id, CancellationToken ct)
    {
        await methods.RejectAsync(id, ct);
        return NoContent();
    }
}
