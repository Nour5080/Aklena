using Aklena.Domain.Common;
using Aklena.Domain.Parties;

namespace Aklena.Domain.Tests.Parties;

public class PartyTests
{
    private static readonly DateTime Now = new(2026, 12, 12, 18, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Party_Create_HostIsParticipant()
    {
        var host = Guid.NewGuid();

        var party = Party.Start(host, Now);

        Assert.NotEqual(Guid.Empty, party.Id);
        Assert.Equal(PartyStatus.Open, party.Status);
        Assert.Equal(host, party.HostUserId);
        Assert.Equal(22, party.Code.Length);
        Assert.Equal(Now, party.CreatedAtUtc);
        Assert.Equal(Now, party.LastActivityUtc);
        Assert.Null(party.DecidedDishId);
        Assert.Null(party.ClosedAtUtc);

        var onlyParticipant = Assert.Single(party.Participants);
        Assert.Equal(host, onlyParticipant.UserId);
        Assert.Null(onlyParticipant.GuestName);
        Assert.False(onlyParticipant.IsGuest);
    }

    [Fact]
    public void PartyCode_Is22UrlSafeChars()
    {
        var code = PartyCode.New();
        var other = PartyCode.New();

        Assert.Equal(22, code.Length);
        Assert.Matches("^[A-Za-z0-9_-]{22}$", code);
        Assert.NotEqual(code, other);
    }

    [Fact]
    public void Party_JoinUserTwice_SameParticipant()
    {
        var user = Guid.NewGuid();
        var party = Party.Start(Guid.NewGuid(), Now);

        var first = party.JoinUser(user, Now);
        var again = party.JoinUser(user, Now.AddMinutes(5));

        Assert.Equal(first.Id, again.Id);
        Assert.Equal(2, party.Participants.Count);
    }

    [Fact]
    public void Party_Join_TwentyFirst_Throws()
    {
        var party = Party.Start(Guid.NewGuid(), Now);
        for (var i = 0; i < Party.MaxParticipants - 1; i++)
            party.JoinUser(Guid.NewGuid(), Now);

        Assert.Equal(Party.MaxParticipants, party.Participants.Count);
        Assert.Throws<StateConflictException>(() => party.JoinUser(Guid.NewGuid(), Now));
        Assert.Throws<StateConflictException>(() => party.JoinGuest("Mona", Now));
        Assert.Equal(Party.MaxParticipants, party.Participants.Count);
    }

    [Fact]
    public void Party_FullParty_ExistingUserCanStillRejoin()
    {
        var host = Guid.NewGuid();
        var party = Party.Start(host, Now);
        var user = Guid.NewGuid();
        var member = party.JoinUser(user, Now);
        for (var i = 0; i < Party.MaxParticipants - 2; i++)
            party.JoinGuest($"Guest {i}", Now);
        Assert.Equal(Party.MaxParticipants, party.Participants.Count);

        var againUser = party.JoinUser(user, Now);
        var againHost = party.JoinUser(host, Now);

        Assert.Equal(member.Id, againUser.Id);
        Assert.Equal(Party.MaxParticipants, party.Participants.Count);
        Assert.Equal(party.Participants[0].Id, againHost.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abcdefghijklmnopqrstuvwxyzABCDE")] // 31 characters
    public void Party_GuestName_TrimmedAndLimited(string name)
    {
        var party = Party.Start(Guid.NewGuid(), Now);

        Assert.Throws<DomainException>(() => party.JoinGuest(name, Now));
    }

    [Fact]
    public void Party_GuestName_IsTrimmed_AndAcceptsThirtyCharacters()
    {
        var party = Party.Start(Guid.NewGuid(), Now);

        var mona = party.JoinGuest("  Mona  ", Now);
        var longest = party.JoinGuest(new string('g', 30), Now);

        Assert.Equal("Mona", mona.GuestName);
        Assert.True(mona.IsGuest);
        Assert.Equal(new string('g', 30), longest.GuestName);
    }

    [Fact]
    public void Party_GuestName_DuplicateIgnoringCase_Throws()
    {
        var party = Party.Start(Guid.NewGuid(), Now);
        party.JoinGuest("Mona", Now);

        Assert.Throws<StateConflictException>(() => party.JoinGuest(" mona ", Now));
    }

    [Fact]
    public void Party_Join_SetsLastActivity()
    {
        var party = Party.Start(Guid.NewGuid(), Now);
        var userJoinedAt = Now.AddMinutes(30);
        var guestJoinedAt = Now.AddMinutes(45);

        party.JoinUser(Guid.NewGuid(), userJoinedAt);
        Assert.Equal(userJoinedAt, party.LastActivityUtc);

        party.JoinGuest("Mona", guestJoinedAt);
        Assert.Equal(guestJoinedAt, party.LastActivityUtc);
    }

    [Fact]
    public void Party_IsInactive_AfterThreeHours()
    {
        var party = Party.Start(Guid.NewGuid(), Now);

        Assert.True(party.IsInactive(Now.AddHours(3)));
        Assert.False(party.IsInactive(Now.AddHours(2).AddMinutes(59)));
    }

    [Fact]
    public void Party_CloseIfInactive_EndsAtLastActivityPlusThreeHours()
    {
        var party = Party.Start(Guid.NewGuid(), Now);
        party.JoinUser(Guid.NewGuid(), Now.AddHours(1)); // last activity is now +1 h

        var closed = party.CloseIfInactive(Now.AddHours(5));

        Assert.True(closed);
        Assert.Equal(PartyStatus.Ended, party.Status);
        Assert.Equal(Now.AddHours(4), party.ClosedAtUtc);
    }

    [Fact]
    public void Party_CloseIfInactive_WhenActive_ChangesNothing()
    {
        var party = Party.Start(Guid.NewGuid(), Now);

        var closed = party.CloseIfInactive(Now.AddHours(2));

        Assert.False(closed);
        Assert.Equal(PartyStatus.Open, party.Status);
        Assert.Null(party.ClosedAtUtc);
    }

    [Fact]
    public void Party_Decide_ClosesIt()
    {
        var party = Party.Start(Guid.NewGuid(), Now);
        var dishId = Guid.NewGuid();
        var decidedAt = Now.AddHours(1);

        party.Decide(dishId, decidedAt);

        Assert.Equal(PartyStatus.Decided, party.Status);
        Assert.Equal(dishId, party.DecidedDishId);
        Assert.Equal(decidedAt, party.ClosedAtUtc);
        Assert.False(party.IsOpen);
    }

    [Fact]
    public void Party_End_ClosesWithoutDish()
    {
        var party = Party.Start(Guid.NewGuid(), Now);
        var endedAt = Now.AddHours(1);

        party.End(endedAt);

        Assert.Equal(PartyStatus.Ended, party.Status);
        Assert.Null(party.DecidedDishId);
        Assert.Equal(endedAt, party.ClosedAtUtc);
        Assert.False(party.IsOpen);
    }

    [Theory]
    [InlineData(true)]  // closed by a decision
    [InlineData(false)] // closed by the host without a decision
    public void Party_Closed_RefusesJoin(bool decided)
    {
        var party = Party.Start(Guid.NewGuid(), Now);
        if (decided)
            party.Decide(Guid.NewGuid(), Now);
        else
            party.End(Now);

        Assert.Throws<StateConflictException>(() => party.JoinUser(Guid.NewGuid(), Now));
        Assert.Throws<StateConflictException>(() => party.JoinGuest("Mona", Now));
        Assert.Throws<StateConflictException>(() => party.Decide(Guid.NewGuid(), Now));
        Assert.Throws<StateConflictException>(() => party.End(Now));
    }

    // ---- the host keeps the party in order (D-77) ----

    [Fact]
    public void Party_Locked_LetsNobodyNewIn()
    {
        var party = Party.Start(Guid.NewGuid(), Now);

        party.SetJoinLocked(true, Now);

        Assert.True(party.JoinLocked);
        Assert.Throws<StateConflictException>(() => party.JoinUser(Guid.NewGuid(), Now));
        Assert.Throws<StateConflictException>(() => party.JoinGuest("Mona", Now));
        Assert.Single(party.Participants);
    }

    [Fact]
    public void Party_Locked_SomeoneInsideCanComeBack()
    {
        var user = Guid.NewGuid();
        var party = Party.Start(Guid.NewGuid(), Now);
        var joined = party.JoinUser(user, Now);
        party.SetJoinLocked(true, Now);

        Assert.Equal(joined.Id, party.JoinUser(user, Now).Id);
    }

    [Fact]
    public void Party_Unlocked_LetsPeopleInAgain()
    {
        var party = Party.Start(Guid.NewGuid(), Now);
        party.SetJoinLocked(true, Now);

        party.SetJoinLocked(false, Now);
        party.JoinGuest("Mona", Now);

        Assert.False(party.JoinLocked);
        Assert.Equal(2, party.Participants.Count);
    }

    [Fact]
    public void Party_Remove_TakesThemOutAndFreesTheirName()
    {
        var party = Party.Start(Guid.NewGuid(), Now);
        var mona = party.JoinGuest("Mona", Now);

        Assert.True(party.Remove(mona.Id, Now));

        Assert.Single(party.Participants);
        Assert.NotEqual(mona.Id, party.JoinGuest("Mona", Now).Id);
    }

    [Fact]
    public void Party_Remove_TheHost_Throws()
    {
        var party = Party.Start(Guid.NewGuid(), Now);

        Assert.Throws<DomainException>(() => party.Remove(party.Participants[0].Id, Now));
        Assert.Single(party.Participants);
    }

    [Fact]
    public void Party_Remove_SomeoneNotThere_ReturnsFalse()
    {
        var party = Party.Start(Guid.NewGuid(), Now);

        Assert.False(party.Remove(Guid.NewGuid(), Now));
    }

    /// <summary>LastActivityUtc is what makes a request that read the party before the change fail (D-65).</summary>
    [Fact]
    public void Party_RemoveAndLock_AreActivity()
    {
        var party = Party.Start(Guid.NewGuid(), Now);
        var mona = party.JoinGuest("Mona", Now);

        party.Remove(mona.Id, Now.AddMinutes(1));
        Assert.Equal(Now.AddMinutes(1), party.LastActivityUtc);

        party.SetJoinLocked(true, Now.AddMinutes(2));
        Assert.Equal(Now.AddMinutes(2), party.LastActivityUtc);
    }

    [Fact]
    public void Party_Closed_RefusesRemoveAndLock()
    {
        var party = Party.Start(Guid.NewGuid(), Now);
        var mona = party.JoinGuest("Mona", Now);
        party.End(Now);

        Assert.Throws<StateConflictException>(() => party.Remove(mona.Id, Now));
        Assert.Throws<StateConflictException>(() => party.SetJoinLocked(true, Now));
    }

    [Fact]
    public void Party_GuestName_WithHiddenCharacters_Throws()
    {
        var party = Party.Start(Guid.NewGuid(), Now);

        Assert.Throws<DomainException>(() => party.JoinGuest("Mo\u200Bna", Now));
        Assert.Single(party.Participants);
    }

    [Fact]
    public void Party_Touch_OpenMovesLastActivity_ClosedThrows()
    {
        var party = Party.Start(Guid.NewGuid(), Now);

        party.Touch(Now.AddMinutes(10));
        Assert.Equal(Now.AddMinutes(10), party.LastActivityUtc);

        party.End(Now.AddMinutes(20));
        Assert.Throws<StateConflictException>(() => party.Touch(Now.AddMinutes(30)));
        Assert.Equal(Now.AddMinutes(20), party.LastActivityUtc);
    }

    [Fact]
    public void Party_Closed_IsNeverInactive()
    {
        var ended = Party.Start(Guid.NewGuid(), Now);
        ended.End(Now);

        var decided = Party.Start(Guid.NewGuid(), Now);
        decided.Decide(Guid.NewGuid(), Now);

        Assert.False(ended.IsInactive(Now.AddHours(10)));
        Assert.False(decided.IsInactive(Now.AddHours(10)));
    }
}
