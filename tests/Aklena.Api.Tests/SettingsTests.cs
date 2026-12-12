using System.Net;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Application.Taste.Dtos;

namespace Aklena.Api.Tests;

[Collection(ApiCollection.Name)]
public class SettingsTests(ApiFactory factory)
{
    private const string Url = "/api/me/settings";

    [Fact]
    public async Task Settings_Default_Is7()
    {
        var (_, client) = await factory.CreateUserClientAsync();

        Assert.Equal(7, (await client.GetFromJsonAsync<SettingsDto>(Url))!.CooldownDays);
    }

    [Fact]
    public async Task Settings_Update_IsSaved()
    {
        var (_, client) = await factory.CreateUserClientAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync(Url, new { cooldownDays = 3 })).StatusCode);
        Assert.Equal(3, (await client.GetFromJsonAsync<SettingsDto>(Url))!.CooldownDays);

        // A second update changes the same row.
        await client.PutAsJsonAsync(Url, new { cooldownDays = 60 });
        Assert.Equal(60, (await client.GetFromJsonAsync<SettingsDto>(Url))!.CooldownDays);
    }

    [Fact]
    public async Task Settings_ArePerUser()
    {
        var (_, first) = await factory.CreateUserClientAsync();
        var (_, second) = await factory.CreateUserClientAsync();

        await first.PutAsJsonAsync(Url, new { cooldownDays = 2 });

        Assert.Equal(7, (await second.GetFromJsonAsync<SettingsDto>(Url))!.CooldownDays);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(61)]
    [InlineData(-5)]
    public async Task Settings_OutOfRange_Returns400(int cooldownDays)
    {
        var (_, client) = await factory.CreateUserClientAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync(Url, new { cooldownDays })).StatusCode);
    }

    [Fact]
    public async Task Settings_Missing_Returns400()
    {
        var (_, client) = await factory.CreateUserClientAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync(Url, new { })).StatusCode);
    }

    [Fact]
    public async Task Settings_Anonymous_Returns401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync(Url)).StatusCode);
}
