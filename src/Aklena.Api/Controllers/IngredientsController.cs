using System.ComponentModel.DataAnnotations;
using Aklena.Application.Catalog;
using Aklena.Application.Catalog.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Aklena.Api.Controllers;

/// <summary>Public: the fridge picker (FR-15).</summary>
[ApiController]
[Route("api/ingredients")]
public class IngredientsController(CatalogQueries catalog) : ControllerBase
{
    /// <param name="search">Arabic or English, also matches ingredients that count as a main one.</param>
    /// <param name="ids">Instead of search: these ids (comma-separated, at most 50), to show saved fridge chips.</param>
    [HttpGet]
    public Task<List<IngredientOptionDto>> Search(
        [MaxLength(100)] string? search, [MaxLength(600)] string? ids, CancellationToken ct) =>
        catalog.SearchIngredientsAsync(search, DishFilter.ParseIds(ids), ct);
}
