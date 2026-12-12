using Aklena.Api.Auth;
using Aklena.Application.Common;
using Aklena.Application.Taste;
using Aklena.Application.Taste.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aklena.Api.Controllers;

[ApiController]
[Route("api/meals")]
[Authorize]
public class MealsController(MealService meals) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<MealLogDto>> History(
        int page = 1, int pageSize = Paging.DefaultPageSize, CancellationToken ct = default) =>
        meals.HistoryAsync(User.Id(), page, pageSize, ct);

    [HttpPost("{id:guid}/undo")]
    public async Task<IActionResult> Undo(Guid id, CancellationToken ct)
    {
        await meals.UndoAsync(User.Id(), id, ct);
        return NoContent();
    }
}
