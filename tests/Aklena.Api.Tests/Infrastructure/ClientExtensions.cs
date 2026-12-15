using System.Net.Http.Headers;
using Aklena.Infrastructure.Identity;
using Aklena.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Aklena.Api.Tests.Infrastructure;

public static class ClientExtensions
{
    /// <summary>
    /// A client with a valid token for the given role, or no token when role is null. The user is a real row,
    /// because the API checks it on every request; the role is only in the token.
    /// </summary>
    public static HttpClient CreateClientAs(this WebApplicationFactory<Program> api, string? role)
    {
        var client = api.CreateClient();
        if (role is not null)
        {
            var user = TestData.NewUser();
            using (var scope = api.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.Users.Add(user);
                db.SaveChanges();
            }

            var token = api.Services.GetRequiredService<JwtTokenService>().Create(user, [role]);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Value);
        }

        return client;
    }
}
