using System.ComponentModel.DataAnnotations;
using Aklena.Application.Catalog;
using Aklena.Application.Catalog.Dtos;
using Aklena.Application.Common;
using Aklena.Domain.Catalog;
using Microsoft.AspNetCore.Mvc;

namespace Aklena.Api.Controllers;

[ApiController]
[Route("api/dishes")]
public class DishesController(CatalogQueries catalog) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<DishSummaryDto>> List(
        Region? region,
        int? cuisineId,
        [MaxLength(200)] string? search,
        int page = 1,
        int pageSize = Paging.DefaultPageSize,
        CancellationToken ct = default) =>
        catalog.ListDishesAsync(region, cuisineId, search, page, pageSize, ct);

    [HttpGet("{id:guid}")]
    public Task<DishDetailsDto> Get(Guid id, CancellationToken ct) => catalog.GetDishAsync(id, ct);
}
