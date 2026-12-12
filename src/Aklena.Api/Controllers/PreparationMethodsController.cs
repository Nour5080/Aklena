using Aklena.Api.Auth;
using Aklena.Application.Content;
using Aklena.Application.Content.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aklena.Api.Controllers;

[ApiController]
public class PreparationMethodsController(PreparationMethodService methods) : ControllerBase
{
    /// <summary>Published methods for everyone, plus the caller's own in any status.</summary>
    [HttpGet("api/dishes/{dishId:guid}/methods")]
    public Task<List<PreparationMethodDto>> List(Guid dishId, CancellationToken ct) =>
        methods.ListForDishAsync(dishId, User.IdOrNull(), ct);

    /// <summary>Waits for the admin's review before anyone else sees it. At most 3 waiting per user.</summary>
    [HttpPost("api/dishes/{dishId:guid}/methods")]
    [Authorize]
    public async Task<ActionResult<PreparationMethodDto>> Submit(Guid dishId, SubmitMethodRequest request, CancellationToken ct)
    {
        var method = await methods.SubmitAsync(dishId, User.Id(), request, ct);
        return CreatedAtAction(nameof(List), new { dishId }, method);
    }

    /// <summary>The author deletes their own method, in any status. Someone else's → 404.</summary>
    [HttpDelete("api/methods/{id:guid}")]
    [Authorize]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await methods.DeleteAsync(id, User.Id(), ct);
        return NoContent();
    }
}
