namespace Aklena.Application.Parties;

/// <summary>
/// Tells the open party screens that something changed (D-62). No data is sent: each screen reloads
/// the party with the normal GET, which has the member checks and the per-person fields.
/// </summary>
public interface IPartyNotifier
{
    Task PartyChangedAsync(Guid partyId, CancellationToken ct);

    /// <summary>Tells the person who was taken out, and closes their connections to this party (D-99).</summary>
    Task RemovedAsync(string code, PartyCaller who);
}
