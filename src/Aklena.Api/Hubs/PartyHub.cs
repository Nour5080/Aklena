using Aklena.Api.Auth;
using Aklena.Application.Common;
using Aklena.Application.Parties;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Aklena.Api.Hubs;

/// <summary>
/// Live party updates (D-62). A member calls Watch(code) and then gets "PartyChanged" after every change.
/// Users and guests both connect; with a hub token, which comes in the query string on this path only (D-75).
/// </summary>
[Authorize(Policy = AuthSetup.PartyHubPolicy)]
public class PartyHub(PartyService parties) : Hub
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

        Guid partyId;
        try
        {
            partyId = await parties.WatchAsync(code, Context.User!.PartyCaller(), Context.ConnectionAborted);
        }
        catch (Exception e) when (e is NotFoundException or ForbiddenException)
        {
            // Only a HubException's message reaches the client; any other error is hidden.
            throw new HubException(e.Message);
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, Group(partyId), Context.ConnectionAborted);
    }
}
