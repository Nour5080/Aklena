using Aklena.Application.Catalog;
using Aklena.Application.Catalog.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Aklena.Api.Controllers;

[ApiController]
[Route("api/cuisines")]
public class CuisinesController(CatalogQueries catalog) : ControllerBase
{
    [HttpGet]
    public Task<List<CuisineDto>> List(bool onlyWithDishes = false, CancellationToken ct = default) =>
        catalog.GetCuisinesAsync(onlyWithDishes, ct);
}
