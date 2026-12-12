using Aklena.Api.Auth;
using Aklena.Application.Taste;
using Aklena.Application.Taste.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aklena.Api.Controllers;

[ApiController]
[Route("api/dishes/{dishId:guid}/reaction")]
[Authorize]
public class ReactionsController(ReactionService reactions) : ControllerBase
{
    [HttpPut]
    public async Task<IActionResult> Set(Guid dishId, SetReactionRequest request, CancellationToken ct)
    {
        await reactions.SetAsync(User.Id(), dishId, request.Liked!.Value, ct);
        return NoContent();
    }

    [HttpDelete]
    public async Task<IActionResult> Clear(Guid dishId, CancellationToken ct)
    {
        await reactions.ClearAsync(User.Id(), dishId, ct);
        return NoContent();
    }
}
