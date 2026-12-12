using Aklena.Application.Parties;
using Microsoft.AspNetCore.SignalR;

namespace Aklena.Api.Hubs;

public class SignalRPartyNotifier(IHubContext<PartyHub> hub) : IPartyNotifier
{
    public Task PartyChangedAsync(Guid partyId, CancellationToken ct) =>
        hub.Clients.Group(PartyHub.Group(partyId)).SendAsync(PartyHub.PartyChanged, ct);
}
