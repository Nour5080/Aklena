using Aklena.Application.Catalog;
using Aklena.Application.Catalog.Dtos;
using Aklena.Application.Common;
using Aklena.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aklena.Api.Controllers;

[ApiController]
[Route("api/admin/ingredients")]
[Authorize(Roles = Roles.Admin)]
public class AdminIngredientsController(IngredientAdminService ingredients) : ControllerBase
{
    /// <summary>Untranslated first, then the most used.</summary>
    [HttpGet]
    public Task<PagedResult<AdminIngredientDto>> List(
        bool untranslated = false, string? search = null,
        int page = 1, int pageSize = Paging.DefaultPageSize, CancellationToken ct = default) =>
        ingredients.ListAsync(untranslated, search, page, pageSize, ct);

    [HttpGet("{id:int}")]
    public Task<AdminIngredientDto> Get(int id, CancellationToken ct) => ingredients.GetAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<AdminIngredientDto>> Create(UpsertIngredientRequest request, CancellationToken ct)
    {
        var ingredient = await ingredients.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = ingredient.Id }, ingredient);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpsertIngredientRequest request, CancellationToken ct)
    {
        await ingredients.UpdateAsync(id, request, ct);
        return NoContent();
    }
}
