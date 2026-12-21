using Aklena.Api.Auth;
using Aklena.Application.Taste;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aklena.Api.Controllers;

[ApiController]
[Route("api/me/fridge")]
[Authorize]
public class FridgeController(FridgeService fridge) : ControllerBase
{
    /// <summary>The ingredient ids, oldest added first.</summary>
    [HttpGet]
    public Task<List<int>> List(CancellationToken ct) => fridge.ListAsync(User.Id(), ct);

    [HttpPut("{ingredientId:int}")]
    public async Task<IActionResult> Add(int ingredientId, CancellationToken ct)
    {
        await fridge.AddAsync(User.Id(), ingredientId, ct);
        return NoContent();
    }

    [HttpDelete("{ingredientId:int}")]
    public async Task<IActionResult> Remove(int ingredientId, CancellationToken ct)
    {
        await fridge.RemoveAsync(User.Id(), ingredientId, ct);
        return NoContent();
    }

    /// <summary>Empties the caller's fridge.</summary>
    [HttpDelete]
    public async Task<IActionResult> Clear(CancellationToken ct)
    {
        await fridge.ClearAsync(User.Id(), ct);
        return NoContent();
    }
}
