using System.Net;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Application.Common;
using Aklena.Application.Content.Dtos;
using Aklena.Domain.Catalog;
using Aklena.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Api.Tests;

[Collection(ApiCollection.Name)]
public class PreparationMethodsTests(ApiFactory factory)
{
    private const string ValidSteps = "Fry the onions, then add the rice and water.";
    private const string AdminQueue = "/api/admin/methods";

    [Fact]
    public async Task Methods_Submit_IsPending()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();

        var response = await SubmitAsync(client, dishId, "  My way  ", ValidSteps);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<PreparationMethodDto>();
        Assert.Equal("PendingReview", dto!.Status);
        Assert.True(dto.IsMine);
        Assert.Equal("My way", dto.Title);
    }

    [Fact]
    public async Task Methods_PendingHiddenFromOthers()
    {
        var (_, author) = await factory.CreateUserClientAsync();
        var (_, other) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        var id = (await SubmitOkAsync(author, dishId, "Pending way")).Id;

        Assert.DoesNotContain(await ListAsync(other, dishId), m => m.Id == id);
        Assert.DoesNotContain(await ListAsync(factory.CreateClientAs(null), dishId), m => m.Id == id);
    }

    [Fact]
    public async Task Methods_AuthorSeesOwnPending()
    {
        var (_, author) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        var id = (await SubmitOkAsync(author, dishId, "Pending way")).Id;

        var mine = Assert.Single(await ListAsync(author, dishId), m => m.Id == id);
        Assert.Equal("PendingReview", mine.Status);
        Assert.True(mine.IsMine);
    }

    [Fact]
    public async Task Methods_Publish_ShowsToEveryone()
    {
        var (_, author) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        var id = (await SubmitOkAsync(author, dishId, "Published way")).Id;

        await PublishAsync(id);

        var anonymous = Assert.Single(await ListAsync(factory.CreateClientAs(null), dishId), m => m.Id == id);
        Assert.Equal("Published", anonymous.Status);
        Assert.False(anonymous.IsMine);

        var own = Assert.Single(await ListAsync(author, dishId), m => m.Id == id);
        Assert.True(own.IsMine);
    }

    [Fact]
    public async Task Methods_ShowDisplayNameNotEmail()
    {
        var (userId, author) = await factory.CreateUserClientAsync();
        var displayName = $"Om Ahmed {Tag()}";
        await factory.QueryAsync(async db =>
        {
            (await db.Users.SingleAsync(u => u.Id == userId)).DisplayName = displayName;
            return await db.SaveChangesAsync();
        });
        var dishId = await factory.AddDishAsync();
        var id = (await SubmitOkAsync(author, dishId, "Named way")).Id;
        await PublishAsync(id);

        var anonymous = factory.CreateClientAs(null);
        var item = Assert.Single(await ListAsync(anonymous, dishId), m => m.Id == id);
        Assert.Equal(displayName, item.AuthorName);

        var raw = await anonymous.GetStringAsync($"/api/dishes/{dishId}/methods");
        Assert.DoesNotContain("@test.local", raw);
    }

    [Fact]
    public async Task Methods_FourthPending_Returns400()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var dishA = await factory.AddDishAsync();
        var dishB = await factory.AddDishAsync();
        var dishC = await factory.AddDishAsync();

        var first = await SubmitOkAsync(client, dishA, "First way");
        await SubmitOkAsync(client, dishB, "Second way");
        await SubmitOkAsync(client, dishA, "Third way");

        Assert.Equal(HttpStatusCode.BadRequest, (await SubmitAsync(client, dishC, "Fourth way", ValidSteps)).StatusCode);

        await PublishAsync(first.Id);

        Assert.Equal(HttpStatusCode.Created, (await SubmitAsync(client, dishC, "Fourth way", ValidSteps)).StatusCode);
    }

    [Fact]
    public async Task Methods_ManyAtOnce_StopAtTheLimit()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();

        var responses = await Task.WhenAll(Enumerable.Range(1, 30)
            .Select(i => Task.Run(() => SubmitAsync(client, dishId, $"Way {i}", ValidSteps))));

        Assert.Equal(3, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(27, responses.Count(r => r.StatusCode == HttpStatusCode.BadRequest));
        Assert.Equal(3, (await ListAsync(client, dishId)).Count);
    }

    [Theory]
    [InlineData("ab", ValidSteps)]
    [InlineData("Good title", "too short")]
    public async Task Methods_TooShort_Returns400(string title, string steps)
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await SubmitAsync(client, dishId, title, steps)).StatusCode);
    }

    [Fact]
    public async Task Methods_StepsOf19CharsAfterTrim_Returns400()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        var steps = "   " + new string('s', 19) + "   ";

        Assert.Equal(HttpStatusCode.BadRequest, (await SubmitAsync(client, dishId, "Good title", steps)).StatusCode);
    }

    [Fact]
    public async Task Methods_DishNotPublished_Returns404()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync(status: DishStatus.PendingReview);

        Assert.Equal(HttpStatusCode.NotFound, (await SubmitAsync(client, dishId, "Good title", ValidSteps)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await factory.CreateClientAs(null).GetAsync($"/api/dishes/{dishId}/methods")).StatusCode);
    }

    [Fact]
    public async Task Methods_DeleteOwn_IsGone()
    {
        var (_, author) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        var id = (await SubmitOkAsync(author, dishId, "Doomed way")).Id;

        Assert.Equal(HttpStatusCode.NoContent, (await author.DeleteAsync($"/api/methods/{id}")).StatusCode);

        Assert.DoesNotContain(await ListAsync(author, dishId), m => m.Id == id);
    }

    [Fact]
    public async Task Methods_DeleteOthers_Returns404()
    {
        var (_, author) = await factory.CreateUserClientAsync();
        var (_, other) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        var id = (await SubmitOkAsync(author, dishId, "Guarded way")).Id;

        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync($"/api/methods/{id}")).StatusCode);
        Assert.Contains(await ListAsync(author, dishId), m => m.Id == id);

        Assert.Equal(HttpStatusCode.NotFound, (await author.DeleteAsync($"/api/methods/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task Methods_Reject_HidesPublished()
    {
        var (_, author) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        var id = (await SubmitOkAsync(author, dishId, "Retracted way")).Id;
        await PublishAsync(id);

        Assert.Equal(HttpStatusCode.NoContent,
            (await factory.CreateClientAs(Roles.Admin).PostAsync($"/api/admin/methods/{id}/reject", null)).StatusCode);

        Assert.DoesNotContain(await ListAsync(factory.CreateClientAs(null), dishId), m => m.Id == id);
        var mine = Assert.Single(await ListAsync(author, dishId), m => m.Id == id);
        Assert.Equal("Rejected", mine.Status);
    }

    [Fact]
    public async Task Methods_AdminQueue_OldestFirst()
    {
        var tag = Tag();
        var (_, author) = await factory.CreateUserClientAsync();
        var nameAr = $"طبق {tag}";
        var dishId = await factory.AddDishAsync(nameAr: nameAr);
        var first = (await SubmitOkAsync(author, dishId, $"First {tag}")).Id;
        var second = (await SubmitOkAsync(author, dishId, $"Second {tag}")).Id;

        // The queue is oldest first, so the new ones may sit past the first page: walk the pages.
        var admin = factory.CreateClientAs(Roles.Admin);
        var queue = new List<AdminMethodDto>();
        for (var page = 1; ; page++)
        {
            var result = await admin.GetFromJsonAsync<PagedResult<AdminMethodDto>>(
                $"{AdminQueue}?status=PendingReview&page={page}&pageSize=50");
            queue.AddRange(result!.Items);
            if (result.Items.Count == 0 || queue.Count >= result.TotalCount)
                break;
        }

        var firstIndex = queue.FindIndex(m => m.Id == first);
        var secondIndex = queue.FindIndex(m => m.Id == second);
        Assert.True(firstIndex >= 0 && secondIndex >= 0);
        Assert.True(firstIndex < secondIndex);

        var item = queue[firstIndex];
        Assert.Equal("Test", item.AuthorName);
        Assert.Equal(nameAr, item.DishNameAr);
    }

    [Theory]
    [InlineData(Roles.User, HttpStatusCode.Forbidden)]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    public async Task Methods_AdminOnly(string? role, HttpStatusCode expected)
    {
        var client = factory.CreateClientAs(role);

        Assert.Equal(expected, (await client.GetAsync(AdminQueue)).StatusCode);
        Assert.Equal(expected, (await client.PostAsync($"{AdminQueue}/{Guid.NewGuid()}/publish", null)).StatusCode);
    }

    [Fact]
    public async Task Methods_AdminUnknownId_Returns404()
    {
        var admin = factory.CreateClientAs(Roles.Admin);
        var id = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync($"{AdminQueue}/{id}/publish", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync($"{AdminQueue}/{id}/reject", null)).StatusCode);
    }

    [Fact]
    public async Task DeletingUser_RemovesTheirMethods()
    {
        var (userId, author) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        var id = (await SubmitOkAsync(author, dishId, "Orphan way")).Id;

        await factory.QueryAsync(async db =>
        {
            db.Users.Remove(await db.Users.SingleAsync(u => u.Id == userId));
            return await db.SaveChangesAsync();
        });

        Assert.False(await factory.QueryAsync(db => db.PreparationMethods.AnyAsync(m => m.Id == id)));
    }

    private static string Tag() => Guid.NewGuid().ToString("N")[..8];

    private static Task<HttpResponseMessage> SubmitAsync(HttpClient client, Guid dishId, string title, string steps) =>
        client.PostAsJsonAsync($"/api/dishes/{dishId}/methods", new { title, instructions = steps });

    private static async Task<PreparationMethodDto> SubmitOkAsync(HttpClient client, Guid dishId, string title)
    {
        var response = await SubmitAsync(client, dishId, title, ValidSteps);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PreparationMethodDto>())!;
    }

    private static async Task<List<PreparationMethodDto>> ListAsync(HttpClient client, Guid dishId) =>
        (await client.GetFromJsonAsync<List<PreparationMethodDto>>($"/api/dishes/{dishId}/methods"))!;

    private async Task PublishAsync(Guid id)
    {
        var response = await factory.CreateClientAs(Roles.Admin).PostAsync($"/api/admin/methods/{id}/publish", null);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
