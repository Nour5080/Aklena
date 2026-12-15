using Aklena.Domain.Common;

namespace Aklena.Domain.Parties;

/// <summary>
/// The household deciding together (FR-18..FR-23, D-56..D-61, D-77). The host is a participant from the start.
/// Rules that depend on the state (full, closed, locked, name taken) throw <see cref="StateConflictException"/> (409);
/// bad input throws <see cref="DomainException"/> (400).
/// </summary>
public class Party
{
    public const int MaxParticipants = 20;
    public static readonly TimeSpan InactiveAfter = TimeSpan.FromHours(3);

    private readonly List<PartyParticipant> _participants = [];

    private Party() { } // for EF Core

    public Guid Id { get; private set; }
    public Guid HostUserId { get; private set; }
    public string Code { get; private set; } = "";
    public PartyStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime LastActivityUtc { get; private set; }
    public Guid? DecidedDishId { get; private set; }
    public DateTime? ClosedAtUtc { get; private set; }

    /// <summary>Nobody new gets in; everyone inside stays (D-77).</summary>
    public bool JoinLocked { get; private set; }

    public IReadOnlyList<PartyParticipant> Participants => _participants;

    public bool IsOpen => Status == PartyStatus.Open;

    /// <summary>A new open party with a new code; the host is its first participant.</summary>
    public static Party Start(Guid hostUserId, DateTime nowUtc)
    {
        var party = new Party
        {
            Id = Guid.NewGuid(),
            HostUserId = hostUserId,
            Code = PartyCode.New(),
            Status = PartyStatus.Open,
            CreatedAtUtc = nowUtc,
            LastActivityUtc = nowUtc
        };
        party._participants.Add(new PartyParticipant(party.Id, hostUserId, null, nowUtc));
        return party;
    }

    /// <summary>Open, but nothing happened for 3 hours or more (D-18, D-61).</summary>
    public bool IsInactive(DateTime nowUtc) => IsOpen && nowUtc - LastActivityUtc >= InactiveAfter;

    /// <summary>Ends an inactive party, dated when it went quiet + 3 h. Returns whether it closed it.</summary>
    public bool CloseIfInactive(DateTime nowUtc)
    {
        if (!IsInactive(nowUtc))
            return false;

        Status = PartyStatus.Ended;
        ClosedAtUtc = LastActivityUtc + InactiveAfter;
        return true;
    }

    /// <summary>A registered user joins. Joining again returns the same participant, also when joining is locked.</summary>
    public PartyParticipant JoinUser(Guid userId, DateTime nowUtc)
    {
        EnsureOpen();
        var existing = _participants.FirstOrDefault(p => p.UserId == userId);
        if (existing is not null)
            return existing;

        return Add(new PartyParticipant(Id, userId, null, nowUtc), nowUtc);
    }

    /// <summary>A guest joins with a name: trimmed, 1–30 characters, unique among the guests (ignoring case).</summary>
    public PartyParticipant JoinGuest(string name, DateTime nowUtc)
    {
        EnsureOpen();
        name = name.Trim();
        if (name.Length is 0 or > PartyParticipant.MaxGuestNameLength)
            throw new DomainException($"The name must be 1 to {PartyParticipant.MaxGuestNameLength} characters.");
        if (!PersonName.IsReadable(name))
            throw new DomainException(PersonName.NotReadable);
        if (_participants.Any(p => string.Equals(p.GuestName, name, StringComparison.OrdinalIgnoreCase)))
            throw new StateConflictException("Someone in the party already uses this name.");

        return Add(new PartyParticipant(Id, null, name, nowUtc), nowUtc);
    }

    /// <summary>
    /// The host takes someone out; their picks go with them. False when they are not in the party. They still have
    /// the link, so only a lock keeps them out (D-77).
    /// </summary>
    public bool Remove(Guid participantId, DateTime nowUtc)
    {
        Touch(nowUtc);
        var participant = _participants.Find(p => p.Id == participantId);
        if (participant is null)
            return false;
        if (participant.UserId == HostUserId)
            throw new DomainException("The host cannot be removed. End the party instead.");

        return _participants.Remove(participant);
    }

    public void SetJoinLocked(bool locked, DateTime nowUtc)
    {
        Touch(nowUtc);
        JoinLocked = locked;
    }

    /// <summary>Something happened (join, add, remove, lock): the 3 h start again. A closed party refuses changes.</summary>
    public void Touch(DateTime nowUtc)
    {
        EnsureOpen();
        LastActivityUtc = nowUtc;
    }

    /// <summary>"We'll eat it" (D-60): the party is decided and closed.</summary>
    public void Decide(Guid dishId, DateTime nowUtc)
    {
        EnsureOpen();
        Status = PartyStatus.Decided;
        DecidedDishId = dishId;
        Close(nowUtc);
    }

    /// <summary>The host closes the party without a decision.</summary>
    public void End(DateTime nowUtc)
    {
        EnsureOpen();
        Status = PartyStatus.Ended;
        Close(nowUtc);
    }

    private PartyParticipant Add(PartyParticipant participant, DateTime nowUtc)
    {
        // The join page looks for the words "locked", "full", "closed" and "name" in these messages.
        if (JoinLocked)
            throw new StateConflictException("The host locked the party: nobody new can join.");
        if (_participants.Count >= MaxParticipants)
            throw new StateConflictException($"The party is full ({MaxParticipants} people).");

        _participants.Add(participant);
        Touch(nowUtc);
        return participant;
    }

    private void Close(DateTime nowUtc)
    {
        ClosedAtUtc = nowUtc;
        LastActivityUtc = nowUtc;
    }

    private void EnsureOpen()
    {
        if (!IsOpen)
            throw new StateConflictException("The party is closed.");
    }
}
