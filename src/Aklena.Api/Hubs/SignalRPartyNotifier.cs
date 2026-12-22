using Aklena.Application.Parties;
using Microsoft.AspNetCore.SignalR;

namespace Aklena.Api.Hubs;

public class SignalRPartyNotifier(IHubContext<PartyHub> hub, PartyConnections connections) : IPartyNotifier
{
    public Task PartyChangedAsync(Guid partyId, CancellationToken ct) =>
        hub.Clients.Group(PartyHub.Group(partyId)).SendAsync(PartyHub.PartyChanged, ct);

    public Task RemovedAsync(string code, PartyCaller who) => connections.CloseAsync(who, code);
}
