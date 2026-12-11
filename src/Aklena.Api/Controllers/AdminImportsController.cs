using Aklena.Application.Catalog;
using Aklena.Application.Catalog.Dtos;
using Aklena.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aklena.Api.Controllers;

[ApiController]
[Route("api/admin/imports")]
[Authorize(Roles = Roles.Admin)]
public class AdminImportsController(ImportService imports) : ControllerBase
{
    [HttpPost("themealdb")]
    public Task<ImportResultDto> ImportFromTheMealDb(ImportRequest request, CancellationToken ct) =>
        imports.ImportAsync(request.Area, ct);
}
