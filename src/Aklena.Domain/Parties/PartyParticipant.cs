namespace Aklena.Domain.Parties;

/// <summary>Someone in a party: a registered user (<see cref="UserId"/>) or a guest (<see cref="GuestName"/>), never both.</summary>
public class PartyParticipant
{
    public const int MaxGuestNameLength = 30;

    private PartyParticipant() { } // for EF Core

    internal PartyParticipant(Guid partyId, Guid? userId, string? guestName, DateTime joinedAtUtc)
    {
        Id = Guid.NewGuid();
        PartyId = partyId;
        UserId = userId;
        GuestName = guestName;
        JoinedAtUtc = joinedAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid PartyId { get; private set; }
    public Guid? UserId { get; private set; }
    public string? GuestName { get; private set; }
    public DateTime JoinedAtUtc { get; private set; }

    public bool IsGuest => UserId is null;
}
