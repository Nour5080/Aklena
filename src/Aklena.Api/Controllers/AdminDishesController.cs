using Aklena.Application.Catalog;
using Aklena.Application.Catalog.Dtos;
using Aklena.Application.Common;
using Aklena.Domain.Catalog;
using Aklena.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aklena.Api.Controllers;

[ApiController]
[Route("api/admin/dishes")]
[Authorize(Roles = Roles.Admin)]
public class AdminDishesController(DishAdminService dishes) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<AdminDishDto>> List(
        DishStatus? status, int page = 1, int pageSize = Paging.DefaultPageSize, CancellationToken ct = default) =>
        dishes.ListAsync(status, page, pageSize, ct);

    [HttpGet("{id:guid}")]
    public Task<AdminDishDto> Get(Guid id, CancellationToken ct) => dishes.GetAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<AdminDishDto>> Create(UpsertDishRequest request, CancellationToken ct)
    {
        var dish = await dishes.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = dish.Id }, dish);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpsertDishRequest request, CancellationToken ct)
    {
        await dishes.UpdateAsync(id, request, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/publish")]
    public async Task<IActionResult> Publish(Guid id, CancellationToken ct)
    {
        await dishes.PublishAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/reject")]
    public async Task<IActionResult> Reject(Guid id, CancellationToken ct)
    {
        await dishes.RejectAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/return-to-review")]
    public async Task<IActionResult> ReturnToReview(Guid id, CancellationToken ct)
    {
        await dishes.ReturnToReviewAsync(id, ct);
        return NoContent();
    }
}
