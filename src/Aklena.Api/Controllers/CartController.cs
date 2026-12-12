using Aklena.Api.Auth;
using Aklena.Application.Taste;
using Aklena.Application.Taste.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aklena.Api.Controllers;

[ApiController]
[Route("api/cart")]
[Authorize]
public class CartController(CartService cart, MealService meals) : ControllerBase
{
    [HttpGet]
    public Task<List<CartItemDto>> List(CancellationToken ct) => cart.ListAsync(User.Id(), ct);

    [HttpPut("{dishId:guid}")]
    public async Task<IActionResult> Add(Guid dishId, CancellationToken ct)
    {
        await cart.AddAsync(User.Id(), dishId, ct);
        return NoContent();
    }

    [HttpDelete("{dishId:guid}")]
    public async Task<IActionResult> Remove(Guid dishId, CancellationToken ct)
    {
        await cart.RemoveAsync(User.Id(), dishId, ct);
        return NoContent();
    }

    /// <summary>"هناكله": logs the meal and clears the cart; undo with POST /api/meals/{id}/undo.</summary>
    [HttpPost("{dishId:guid}/eat")]
    public Task<EatResultDto> Eat(Guid dishId, CancellationToken ct) => meals.EatFromCartAsync(User.Id(), dishId, ct);
}
