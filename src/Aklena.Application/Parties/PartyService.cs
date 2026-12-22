using Aklena.Application.Abstractions;
using Aklena.Application.Common;
using Aklena.Application.Parties.Dtos;
using Aklena.Application.Taste;
using Aklena.Domain.Catalog;
using Aklena.Domain.Common;
using Aklena.Domain.Parties;
using Aklena.Domain.Taste;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Aklena.Application.Parties;

/// <summary>Everything a party does (D-56..D-61, D-77).</summary>
public class PartyService(IAppDbContext db, IUserDirectory users, TimeProvider time, IPartyNotifier notifier)
{
    private DateTime Now => time.GetUtcNow().UtcDateTime;

    /// <summary>A new party, or the host's party that is still open (D-57).</summary>
    public Task<PartyStartResult> StartAsync(Guid hostUserId, CancellationToken ct) => db.RepeatOnConflictAsync(async () =>
    {
        var now = Now;
        var open = await db.Parties
            .Where(p => p.HostUserId == hostUserId && p.Status == PartyStatus.Open)
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToListAsync(ct);

        // A party left open for 3 h closes now (D-61); the newest one still open is given back.
        Party? current = null;
        foreach (var party in open)
        {
            if (!party.CloseIfInactive(now))
                current ??= party;
        }

        var created = current is null;
        if (current is null)
        {
            current = Party.Start(hostUserId, now);
            db.Parties.Add(current);
        }

        await db.SaveChangesAsync(ct);
        return new PartyStartResult(current.Code, created);
    });

    /// <summary>For the join page; anyone with the link. 404 for an unknown code.</summary>
    public async Task<PartyPreviewDto> PreviewAsync(string code, CancellationToken ct)
    {
        var party = await FindAsync(code, ct);
        var names = await users.DisplayNamesAsync([party.HostUserId], ct);
        return new PartyPreviewDto(names.GetValueOrDefault(party.HostUserId, ""), party.Status, party.Participants.Count);
    }

    /// <summary>A user joins with their account (again = same participant); a visitor needs a guest name.</summary>
    public Task<PartyJoinResult> JoinAsync(string code, Guid? userId, string? guestName, CancellationToken ct) => db.RepeatOnConflictAsync(async () =>
    {
        var party = await FindAsync(code, ct);
        var participant = userId is { } id
            ? party.JoinUser(id, Now)
            : party.JoinGuest(guestName ?? "", Now);

        // The database sees some names as equal that C# does not ("منى" and "منـى"), and its unique index decides.
        // Account names are compared the same way: a guest cannot call themselves like the host (D-77).
        if (participant.GuestName is { } name)
        {
            var userIds = party.Participants.Where(p => p.UserId is not null).Select(p => p.UserId!.Value).ToList();
            if (await db.PartyParticipants.AnyAsync(p => p.PartyId == party.Id && p.GuestName == name, ct)
                || await users.AnyHasNameAsync(userIds, name, ct))
                throw new ConflictException("Someone in the party already uses this name.");
        }

        await db.SaveChangesAsync(ct);
        await notifier.PartyChangedAsync(party.Id, ct);
        return new PartyJoinResult(party.Id, participant.Id, participant.IsGuest);
    });

    /// <summary>Members only: 404 unknown code or a guest of another party, 403 a user who has not joined.</summary>
    public async Task<PartyDto> GetAsync(string code, PartyCaller caller, CancellationToken ct)
    {
        var party = await FindAsync(code, ct);
        var me = FindMember(party, caller);

        var userIds = party.Participants.Where(p => p.UserId is not null).Select(p => p.UserId!.Value).ToList();
        var names = await users.DisplayNamesAsync(userIds, ct);
        var participants = party.Participants
            .OrderBy(p => p.UserId != party.HostUserId).ThenBy(p => p.JoinedAtUtc)
            .Select(p => new PartyParticipantDto(
                p.Id,
                p.GuestName ?? names.GetValueOrDefault(p.UserId!.Value, ""),
                p.IsGuest,
                p.UserId == party.HostUserId))
            .ToList();

        // A dish rejected after it was added is hidden, like in the personal cart.
        var lines = await (
                from line in db.PartyCartItems
                join dish in db.Dishes on line.DishId equals dish.Id
                where line.PartyId == party.Id && dish.Status == DishStatus.Published
                select new { line.DishId, dish.NameAr, dish.ImageUrl, line.ParticipantId, line.AddedAtUtc })
            .ToListAsync(ct);
        var cart = lines
            .GroupBy(l => l.DishId)
            .Select(g => g.OrderBy(l => l.AddedAtUtc).ThenBy(l => l.ParticipantId).ToList())
            .OrderByDescending(g => g.Count).ThenBy(g => g[0].AddedAtUtc).ThenBy(g => g[0].DishId)
            .Select(g => new PartyCartLineDto(
                g[0].DishId,
                g[0].NameAr!,
                g[0].ImageUrl,
                g.Count,
                g.Select(l => l.ParticipantId).ToList(),
                g.Any(l => l.ParticipantId == me.Id)))
            .ToList();

        // Published only, like the cart lines above: a dish rejected after the decision is hidden (D-95).
        // The screen shows "decided" without a dish when there is none; history keeps it (D-60).
        var decided = party.DecidedDishId is { } dishId
            ? await db.Dishes.Where(d => d.Id == dishId && d.Status == DishStatus.Published)
                .Select(d => new PartyDishDto(d.Id, d.NameAr!, d.ImageUrl))
                .SingleOrDefaultAsync(ct)
            : null;

        return new PartyDto(party.Code, party.Status, me.UserId == party.HostUserId, me.Id, participants, cart, decided);
    }

    /// <summary>
    /// Adds the caller's own line (D-59): a published dish, adding twice is nothing, at most
    /// PartyCartItem.MaxDishes different dishes. A registered user's add counts interest (D-43); a guest's does not.
    /// </summary>
    public Task AddToCartAsync(string code, PartyCaller caller, Guid dishId, CancellationToken ct) => db.RepeatOnConflictAsync(async () =>
    {
        var party = await FindAsync(code, ct);
        var me = FindMember(party, caller);
        var now = Now;
        party.Touch(now); // a closed party refuses changes (409); saved only with the change below

        if (!await db.Dishes.AnyAsync(d => d.Id == dishId && d.Status == DishStatus.Published, ct))
            throw new NotFoundException("Dish not found.");

        var lines = db.PartyCartItems.Where(c => c.PartyId == party.Id);
        if (await lines.AnyAsync(c => c.ParticipantId == me.Id && c.DishId == dishId, ct))
            return; // already picked: nothing to do

        // The limit counts different dishes, so joining someone else's pick always works.
        if (!await lines.AnyAsync(c => c.DishId == dishId, ct))
        {
            var dishes = await (
                    from line in lines
                    join dish in db.Dishes on line.DishId equals dish.Id
                    where dish.Status == DishStatus.Published
                    select line.DishId)
                .Distinct()
                .CountAsync(ct);
            if (dishes >= PartyCartItem.MaxDishes)
                throw new DomainException($"The party cart can hold at most {PartyCartItem.MaxDishes} dishes.");
        }

        await using var transaction = await SaveActivityFirstAsync(ct);
        db.PartyCartItems.Add(new PartyCartItem { PartyId = party.Id, DishId = dishId, ParticipantId = me.Id, AddedAtUtc = now });
        if (me.UserId is { } userId)
            await InterestCounter.CountAsync(db, userId, dishId, now, ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct); // the line, the interest and the activity together
        await notifier.PartyChangedAsync(party.Id, ct);
    });

    /// <summary>Removes the caller's own line only; 404 when they have none for this dish.</summary>
    public Task RemoveFromCartAsync(string code, PartyCaller caller, Guid dishId, CancellationToken ct) => db.RepeatOnConflictAsync(async () =>
    {
        var party = await FindAsync(code, ct);
        var me = FindMember(party, caller);
        party.Touch(Now);

        var line = await db.PartyCartItems.SingleOrDefaultAsync(
                c => c.PartyId == party.Id && c.ParticipantId == me.Id && c.DishId == dishId, ct)
            ?? throw new NotFoundException("You have not picked this dish.");

        await using var transaction = await SaveActivityFirstAsync(ct);
        db.PartyCartItems.Remove(line);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await notifier.PartyChangedAsync(party.Id, ct);
    });

    /// <summary>
    /// "We'll eat it" (D-60): host only (403 otherwise); the dish must be in the party cart (400 otherwise).
    /// One MealLog (Source Party) for every registered participant; guests get nothing; personal carts stay.
    /// The party becomes Decided and closes. No undo.
    /// </summary>
    public Task DecideAsync(string code, PartyCaller caller, Guid dishId, CancellationToken ct) => db.RepeatOnConflictAsync(async () =>
    {
        var party = await FindHostAsync(code, caller, ct);
        var now = Now;
        party.Touch(now); // a closed party refuses changes (409)

        var inCart = await (
                from line in db.PartyCartItems
                join dish in db.Dishes on line.DishId equals dish.Id
                where line.PartyId == party.Id && line.DishId == dishId && dish.Status == DishStatus.Published
                select line)
            .AnyAsync(ct);
        if (!inCart)
            throw new DomainException("Choose a dish from the party cart.");

        party.Decide(dishId, now);
        foreach (var userId in party.Participants.Where(p => p.UserId is not null).Select(p => p.UserId!.Value))
        {
            db.MealLogs.Add(new MealLog
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                DishId = dishId,
                EatenAtUtc = now,
                Source = MealLogSource.Party // ClearedCart stays empty: personal carts are not touched
            });
        }

        await db.SaveChangesAsync(ct); // the decision and every meal together
        await notifier.PartyChangedAsync(party.Id, ct);
    });

    /// <summary>The host closes the party without a decision (D-57); nothing is logged.</summary>
    public Task EndAsync(string code, PartyCaller caller, CancellationToken ct) => db.RepeatOnConflictAsync(async () =>
    {
        var party = await FindHostAsync(code, caller, ct);
        party.End(Now);
        await db.SaveChangesAsync(ct);
        await notifier.PartyChangedAsync(party.Id, ct);
    });

    /// <summary>The host takes someone out (D-77); the database deletes their picks with them.</summary>
    public Task RemoveAsync(string code, PartyCaller caller, Guid participantId, CancellationToken ct) => db.RepeatOnConflictAsync(async () =>
    {
        var party = await FindHostAsync(code, caller, ct);
        var now = Now;
        party.Touch(now); // a closed party refuses changes (409)

        await using var transaction = await SaveActivityFirstAsync(ct);
        var person = party.Participants.SingleOrDefault(p => p.Id == participantId);
        if (person is null || !party.Remove(participantId, now))
            throw new NotFoundException("This person is not in the party.");
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await notifier.RemovedAsync(party.Code, person.UserId is { } userId
            ? PartyCaller.User(userId)
            : PartyCaller.Guest(party.Id, person.Id));
        await notifier.PartyChangedAsync(party.Id, CancellationToken.None); // saved, so the others hear of it anyway
    });

    /// <summary>For the hub (D-62): the party id when the caller is a member; same errors as GetAsync.</summary>
    public async Task<Guid> WatchAsync(string code, PartyCaller caller, CancellationToken ct)
    {
        var party = await FindAsync(code, ct);
        FindMember(party, caller);
        return party.Id;
    }

    /// <summary>
    /// After Touch and before changing people or picks: saves only the party's activity, in a transaction the caller
    /// commits. Either the party's row is now ours until then, or someone else changed it and we stop here. In one
    /// save, EF sends everything together, so a request that lost would still lock picks the winner needs (a deadlock).
    /// </summary>
    private async Task<IDbContextTransaction> SaveActivityFirstAsync(CancellationToken ct)
    {
        var transaction = await db.BeginTransactionAsync(ct);
        try
        {
            await db.SaveChangesAsync(ct);
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    /// <summary>The party with its participants; a party left for 3 h is closed here (D-61).</summary>
    private Task<Party> FindAsync(string code, CancellationToken ct) => db.RepeatOnConflictAsync(async () =>
    {
        var party = await db.Parties.Include(p => p.Participants).SingleOrDefaultAsync(p => p.Code == code, ct);

        // The database compares text without case, but a code is case-sensitive.
        if (party is null || !string.Equals(party.Code, code, StringComparison.Ordinal))
            throw new NotFoundException("Party not found.");

        if (party.CloseIfInactive(Now))
        {
            await db.SaveChangesAsync(ct);
            await notifier.PartyChangedAsync(party.Id, ct); // open screens learn that it closed
        }
        return party;
    });

    /// <summary>The party, when the caller is its host: 403 for any other member (a guest is never the host).</summary>
    private async Task<Party> FindHostAsync(string code, PartyCaller caller, CancellationToken ct)
    {
        var party = await FindAsync(code, ct);
        if (FindMember(party, caller).UserId != party.HostUserId)
            throw new ForbiddenException("Only the host can do this.");
        return party;
    }

    /// <summary>
    /// A guest token works only for its own party: for any other party it is a 404, as if the party did not
    /// exist. A registered user who has not joined gets a 403 (they can join with the link).
    /// </summary>
    private static PartyParticipant FindMember(Party party, PartyCaller caller)
    {
        if (caller.IsGuest)
        {
            return (party.Id == caller.GuestPartyId
                    ? party.Participants.SingleOrDefault(p => p.Id == caller.GuestParticipantId && p.IsGuest)
                    : null)
                ?? throw new NotFoundException("Party not found.");
        }

        return party.Participants.SingleOrDefault(p => p.UserId == caller.UserId)
            ?? throw new ForbiddenException("Join the party first.");
    }
}
