using System.Collections.Concurrent;
using Aklena.Api.Auth;
using Aklena.Application.Parties;
using Microsoft.AspNetCore.SignalR;

namespace Aklena.Api.Hubs;

/// <summary>
/// Who watches which party, so the server can close a connection itself (D-99): SignalR does not keep such a list.
/// In memory, so it is right for one server (D-02).
/// </summary>
public class PartyConnections(IHubContext<PartyHub> hub)
{
    private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(2);
    private readonly ConcurrentDictionary<string, Watcher> _watchers = new();

    public void Add(HubCallerContext connection, string code) =>
        _watchers[connection.ConnectionId] = new Watcher(connection, connection.User!.PartyCaller(), code);

    public void Forget(string connectionId) => _watchers.TryRemove(connectionId, out _);

    /// <summary>
    /// Closes this person's connections to one party, or all of them without a code. Call it after the change is
    /// saved. It takes no CancellationToken: the change is done, so the caller leaving must not stop this.
    /// </summary>
    public Task CloseAsync(PartyCaller who, string? code = null) => Task.WhenAll(_watchers.Values
        .Where(w => w.Who == who && (code is null || w.Code == code))
        .Select(async watcher =>
        {
            // The last message makes their page reload the party and see that they are out. Someone who stops reading
            // could hold it up, so it does not wait for long.
            var told = hub.Clients.Client(watcher.Connection.ConnectionId).SendAsync(PartyHub.PartyChanged);
            await Task.WhenAny(told, Task.Delay(MaxWait));
            watcher.Connection.Abort();
        }));

    private record Watcher(HubCallerContext Connection, PartyCaller Who, string Code);
}
