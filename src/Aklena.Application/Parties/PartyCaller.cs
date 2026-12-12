namespace Aklena.Application.Parties;

/// <summary>
/// Who calls a party endpoint (D-58): a registered user (normal token) or a guest (party token).
/// A guest token belongs to one party and one participant; it never carries a user id.
/// </summary>
public readonly record struct PartyCaller(Guid? UserId, Guid? GuestPartyId, Guid? GuestParticipantId)
{
    public static PartyCaller User(Guid userId) => new(userId, null, null);

    public static PartyCaller Guest(Guid partyId, Guid participantId) => new(null, partyId, participantId);

    public bool IsGuest => UserId is null;
}
