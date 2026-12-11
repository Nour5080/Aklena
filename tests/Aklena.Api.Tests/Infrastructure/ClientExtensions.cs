using System.Net.Http.Headers;
using Aklena.Infrastructure.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Aklena.Api.Tests.Infrastructure;

public static class ClientExtensions
{
    /// <summary>A client with a valid token for the given role, or no token when role is null.</summary>
    public static HttpClient CreateClientAs(this WebApplicationFactory<Program> api, string? role)
    {
        var client = api.CreateClient();
        if (role is not null)
        {
            var token = api.Services.GetRequiredService<JwtTokenService>().Create(Guid.NewGuid(), [role]);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Value);
        }

        return client;
    }
}
