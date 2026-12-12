using System.ComponentModel.DataAnnotations;
using Aklena.Api.Auth;
using Aklena.Application.Catalog;
using Aklena.Application.Catalog.Dtos;
using Aklena.Application.Common;
using Aklena.Domain.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aklena.Api.Controllers;

[ApiController]
[Route("api/dishes")]
public class DishesController(CatalogQueries catalog) : ControllerBase
{
    /// <summary>Visitors: by Arabic name. Logged in: by the user's own ranking.</summary>
    [HttpGet]
    public Task<PagedResult<DishSummaryDto>> List(
        Region? region,
        int? cuisineId,
        [MaxLength(200)] string? search,
        int page = 1,
        int pageSize = Paging.DefaultPageSize,
        CancellationToken ct = default) =>
        catalog.ListDishesAsync(User.IdOrNull(), region, cuisineId, search, page, pageSize, ct);

    /// <summary>"اختارلي" (D-45).</summary>
    [HttpGet("pick")]
    [Authorize]
    public Task<DishSummaryDto> Pick(Region? region, int? cuisineId, CancellationToken ct) =>
        catalog.PickAsync(User.Id(), region, cuisineId, ct);

    [HttpGet("{id:guid}")]
    public Task<DishDetailsDto> Get(Guid id, CancellationToken ct) => catalog.GetDishAsync(id, User.IdOrNull(), ct);
}
