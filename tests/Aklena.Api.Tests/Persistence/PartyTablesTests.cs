using Aklena.Api.Tests.Infrastructure;
using Aklena.Domain.Parties;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Api.Tests.Persistence;

[Collection(ApiCollection.Name)]
public class PartyTablesTests(ApiFactory factory)
{
    private static readonly DateTime Now = new(2026, 12, 12, 18, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Party_SavesWithParticipantsAndCart()
    {
        var (hostId, _) = await factory.CreateUserClientAsync();
        var (guestUserId, _) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        var tag = Tag();

        var party = Party.Start(hostId, Now);
        party.JoinUser(guestUserId, Now);
        party.JoinGuest($"Guest {tag}", Now);
        var host = party.Participants.Single(p => p.UserId == hostId);
        var guest = party.Participants.Single(p => p.IsGuest);

        await factory.QueryAsync(db =>
        {
            db.Parties.Add(party);
            db.PartyCartItems.Add(new PartyCartItem { PartyId = party.Id, DishId = dishId, ParticipantId = host.Id, AddedAtUtc = Now });
            db.PartyCartItems.Add(new PartyCartItem { PartyId = party.Id, DishId = dishId, ParticipantId = guest.Id, AddedAtUtc = Now });
            return db.SaveChangesAsync();
        });

        var loaded = await factory.QueryAsync(db =>
            db.Parties.Include(p => p.Participants).SingleAsync(p => p.Id == party.Id));
        var cartLines = await factory.QueryAsync(db =>
            db.PartyCartItems.CountAsync(c => c.PartyId == party.Id));

        Assert.Equal(party.Code, loaded.Code);
        Assert.Equal(PartyStatus.Open, loaded.Status);
        Assert.Equal(3, loaded.Participants.Count);
        Assert.Equal(2, cartLines);
    }

    [Fact]
    public async Task Party_CodeIsUnique()
    {
        var (firstHost, _) = await factory.CreateUserClientAsync();
        var (secondHost, _) = await factory.CreateUserClientAsync();
        var first = Party.Start(firstHost, Now);
        await factory.QueryAsync(db =>
        {
            db.Parties.Add(first);
            return db.SaveChangesAsync();
        });

        var second = Party.Start(secondHost, Now);
        await Assert.ThrowsAsync<DbUpdateException>(() => factory.QueryAsync(db =>
        {
            db.Parties.Add(second);
            db.Entry(second).Property(p => p.Code).CurrentValue = first.Code;
            return db.SaveChangesAsync();
        }));
    }

    [Fact]
    public async Task Party_SecondOpenForTheHost_RejectedByDb()
    {
        var (hostId, _) = await factory.CreateUserClientAsync();
        var closed = Party.Start(hostId, Now);
        closed.End(Now);
        await AddAsync(closed);
        await AddAsync(Party.Start(hostId, Now)); // closed ones do not count

        await Assert.ThrowsAsync<DbUpdateException>(() => AddAsync(Party.Start(hostId, Now)));

        Task<int> AddAsync(Party party) => factory.QueryAsync(db =>
        {
            db.Parties.Add(party);
            return db.SaveChangesAsync();
        });
    }

    [Fact]
    public async Task Party_SameUserTwice_RejectedByDb()
    {
        var (hostId, _) = await factory.CreateUserClientAsync();
        var (guestUserId, _) = await factory.CreateUserClientAsync();
        var party = Party.Start(hostId, Now);
        party.JoinUser(guestUserId, Now);
        await factory.QueryAsync(db =>
        {
            db.Parties.Add(party);
            return db.SaveChangesAsync();
        });

        // The domain would never do this; the unique index must refuse it anyway.
        var error = await Assert.ThrowsAnyAsync<Exception>(() => factory.QueryAsync(db =>
            db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO PartyParticipants (Id, PartyId, UserId, GuestName, JoinedAtUtc) VALUES ({Guid.NewGuid()}, {party.Id}, {guestUserId}, NULL, {DateTime.UtcNow})")));

        Assert.True(error.Message.Contains("IX_PartyParticipants_PartyId_UserId") || error.Message.Contains("duplicate"),
            error.Message);
    }

    [Fact]
    public async Task Party_UserAndGuestNameTogether_RejectedByDb()
    {
        var (hostId, _) = await factory.CreateUserClientAsync();
        var (outsiderId, _) = await factory.CreateUserClientAsync();
        var party = Party.Start(hostId, Now);
        await factory.QueryAsync(db =>
        {
            db.Parties.Add(party);
            return db.SaveChangesAsync();
        });

        // A row with both a user and a guest name breaks the check constraint.
        var error = await Assert.ThrowsAnyAsync<Exception>(() => factory.QueryAsync(db =>
            db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO PartyParticipants (Id, PartyId, UserId, GuestName, JoinedAtUtc) VALUES ({Guid.NewGuid()}, {party.Id}, {outsiderId}, {"Ghost " + Tag()}, {DateTime.UtcNow})")));

        Assert.Contains("CK_PartyParticipants_UserOrGuest", error.Message);
    }

    [Fact]
    public async Task DeletingHost_RemovesTheirParties()
    {
        var (hostId, _) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        var tag = Tag();
        var party = Party.Start(hostId, Now);
        party.JoinGuest($"Guest {tag}", Now);
        var host = party.Participants.Single(p => p.UserId == hostId);
        await factory.QueryAsync(db =>
        {
            db.Parties.Add(party);
            db.PartyCartItems.Add(new PartyCartItem { PartyId = party.Id, DishId = dishId, ParticipantId = host.Id, AddedAtUtc = Now });
            return db.SaveChangesAsync();
        });

        await factory.QueryAsync(async db =>
        {
            db.Users.Remove(await db.Users.SingleAsync(u => u.Id == hostId));
            return await db.SaveChangesAsync();
        });

        var partyCount = await factory.QueryAsync(db => db.Parties.CountAsync(p => p.Id == party.Id));
        var participantCount = await factory.QueryAsync(db => db.PartyParticipants.CountAsync(p => p.PartyId == party.Id));
        var cartCount = await factory.QueryAsync(db => db.PartyCartItems.CountAsync(c => c.PartyId == party.Id));

        Assert.Equal(0, partyCount);
        Assert.Equal(0, participantCount);
        Assert.Equal(0, cartCount);
    }

    [Fact]
    public async Task DeletingParty_RemovesParticipantsAndLines()
    {
        var (hostId, _) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        var tag = Tag();
        var party = Party.Start(hostId, Now);
        party.JoinGuest($"Guest {tag}", Now);
        var host = party.Participants.Single(p => p.UserId == hostId);
        var guest = party.Participants.Single(p => p.IsGuest);
        await factory.QueryAsync(db =>
        {
            db.Parties.Add(party);
            db.PartyCartItems.Add(new PartyCartItem { PartyId = party.Id, DishId = dishId, ParticipantId = host.Id, AddedAtUtc = Now });
            db.PartyCartItems.Add(new PartyCartItem { PartyId = party.Id, DishId = dishId, ParticipantId = guest.Id, AddedAtUtc = Now });
            return db.SaveChangesAsync();
        });

        await factory.QueryAsync(async db =>
        {
            var loaded = await db.Parties.Include(p => p.Participants).SingleAsync(p => p.Id == party.Id);
            db.Parties.Remove(loaded);
            return await db.SaveChangesAsync();
        });

        var participantCount = await factory.QueryAsync(db => db.PartyParticipants.CountAsync(p => p.PartyId == party.Id));
        var cartCount = await factory.QueryAsync(db => db.PartyCartItems.CountAsync(c => c.PartyId == party.Id));

        Assert.Equal(0, participantCount);
        Assert.Equal(0, cartCount);
    }

    private static string Tag() => Guid.NewGuid().ToString("N")[..8];
}
