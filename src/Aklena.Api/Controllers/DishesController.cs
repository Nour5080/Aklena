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
    /// <summary>Visitors: by Arabic name. Logged in: by the user's own ranking. With have: by % first.</summary>
    /// <param name="have">Fridge: comma-separated main ingredient ids, at most 50 (D-49).</param>
    [HttpGet]
    public Task<PagedResult<DishSummaryDto>> List(
        Region? region,
        int? cuisineId,
        [MaxLength(200)] string? search,
        [Range(1, 1440)] int? maxMinutes,
        Effort? effort,
        MealTimes? meal,
        [MaxLength(600)] string? have,
        int page = 1,
        int pageSize = Paging.DefaultPageSize,
        CancellationToken ct = default) =>
        catalog.ListDishesAsync(
            User.IdOrNull(),
            new DishFilter(region, cuisineId, search, maxMinutes, effort, DishFilter.ParseIds(have), meal),
            page, pageSize, ct);

    /// <summary>"اختارلي" (D-45, D-50, D-53, D-85): the same filters as the list, except search.</summary>
    /// <param name="skip">The last picks, newest first, at most 10: <c>skip=id&amp;skip=id</c>.</param>
    [HttpGet("pick")]
    [Authorize]
    public Task<DishSummaryDto> Pick(
        Region? region, int? cuisineId, [Range(1, 1440)] int? maxMinutes, Effort? effort, MealTimes? meal,
        [MaxLength(600)] string? have, [FromQuery, MaxLength(10)] Guid[]? skip, CancellationToken ct) =>
        catalog.PickAsync(
            User.Id(),
            new DishFilter(region, cuisineId, null, maxMinutes, effort, DishFilter.ParseIds(have), meal),
            skip ?? [], ct);

    [HttpGet("{id:guid}")]
    public Task<DishDetailsDto> Get(Guid id, CancellationToken ct) => catalog.GetDishAsync(id, User.IdOrNull(), ct);
}
