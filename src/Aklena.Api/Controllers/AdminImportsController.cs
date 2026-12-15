using Aklena.Application.Catalog;
using Aklena.Application.Catalog.Dtos;
using Aklena.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aklena.Api.Controllers;

[ApiController]
[Route("api/admin/imports")]
[Authorize(Roles = Roles.Admin)]
public class AdminImportsController(ImportService imports, HomeDishService homeDishes) : ControllerBase
{
    [HttpPost("themealdb")]
    public Task<ImportResultDto> ImportFromTheMealDb(ImportRequest request, CancellationToken ct) =>
        imports.ImportAsync(request.Area, ct);

    /// <summary>Fills ingredients for imported dishes that have none (D-47). Never touches a dish that has them.</summary>
    [HttpPost("ingredients")]
    public Task<FillIngredientsResultDto> FillIngredients(CancellationToken ct) =>
        imports.FillIngredientsAsync(ct);

    /// <summary>Adds our own Egyptian recipes, waiting for review (D-70). Safe to repeat.</summary>
    [HttpPost("home-dishes")]
    public Task<AddHomeDishesResultDto> AddHomeDishes(CancellationToken ct) => homeDishes.AddAsync(ct);
}
