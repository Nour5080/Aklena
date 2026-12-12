using Aklena.Api.Auth;
using Aklena.Application.Taste;
using Aklena.Application.Taste.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aklena.Api.Controllers;

[ApiController]
[Route("api/me/settings")]
[Authorize]
public class SettingsController(SettingsService settings) : ControllerBase
{
    [HttpGet]
    public Task<SettingsDto> Get(CancellationToken ct) => settings.GetAsync(User.Id(), ct);

    [HttpPut]
    public async Task<IActionResult> Update(UpdateSettingsRequest request, CancellationToken ct)
    {
        await settings.UpdateAsync(User.Id(), request.CooldownDays!.Value, ct);
        return NoContent();
    }
}
