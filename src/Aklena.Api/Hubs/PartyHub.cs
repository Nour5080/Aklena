using Aklena.Api.Auth;
using Aklena.Application.Common;
using Aklena.Application.Parties;
using Aklena.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Aklena.Api.Hubs;

/// <summary>
/// Live party updates (D-62). A member calls Watch(code) and then gets "PartyChanged" after every change.
/// Users and guests both connect; with a hub token, which comes in the query string on this path only (D-75).
/// </summary>
[Authorize(Policy = AuthSetup.PartyHubPolicy)]
public class PartyHub(PartyService parties, PartyConnections connections, AppDbContext db) : Hub
{
    public const string Path = "/hubs/party";
    public const string PartyChanged = nameof(PartyChanged);

    private const string WatchCalled = nameof(WatchCalled);

    public static string Group(Guid partyId) => $"party:{partyId}";

    /// <summary>
    /// Joins the party's group; fails for a code the caller is not a member of. Once per connection (D-94): the rate
    /// limiter counts HTTP requests, so it does not see the messages on an open connection.
    /// </summary>
    public async Task Watch(string code)
    {
        // Before the query, so a failed call counts too. SignalR runs one call at a time per connection.
        if (!Context.Items.TryAdd(WatchCalled, true))
            throw new HubException("Watch can be called only once per connection.");

        // Before the checks: whoever is taken out from here on is found in the list and closed (D-99).
        connections.Add(Context, code);

        var caller = Context.User!.PartyCaller();
        Guid partyId;
        try
        {
            // The hub token lives a minute, so it can be older than a logout from all devices.
            if (!caller.IsGuest && await db.IsCancelledAsync(Context.User!))
                throw new ForbiddenException("This login was cancelled.");

            partyId = await parties.WatchAsync(code, caller, Context.ConnectionAborted);
        }
        catch (Exception e) when (e is NotFoundException or ForbiddenException)
        {
            connections.Forget(Context.ConnectionId);
            // Only a HubException's message reaches the client; any other error is hidden.
            throw new HubException(e.Message);
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, Group(partyId), Context.ConnectionAborted);
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        connections.Forget(Context.ConnectionId);
        return Task.CompletedTask;
    }
}
