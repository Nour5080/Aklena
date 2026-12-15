using Aklena.Application.Abstractions;
using Aklena.Application.Common;
using Aklena.Application.Parties.Dtos;
using Aklena.Application.Taste;
using Aklena.Domain.Catalog;
using Aklena.Domain.Common;
using Aklena.Domain.Parties;
using Aklena.Domain.Taste;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Parties;

/// <summary>Starting, joining and reading a party (D-56..D-61).</summary>
public class PartyService(IAppDbContext db, IUserDirectory users, TimeProvider time, IPartyNotifier notifier)
{
    private DateTime Now => time.GetUtcNow().UtcDateTime;

    /// <summary>A new party, or the host's party that is still open (D-57).</summary>
    public async Task<PartyStartResult> StartAsync(Guid hostUserId, CancellationToken ct)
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
    }

    /// <summary>For the join page; anyone with the link. 404 for an unknown code.</summary>
    public async Task<PartyPreviewDto> PreviewAsync(string code, CancellationToken ct)
    {
        var party = await FindAsync(code, ct);
        var names = await users.DisplayNamesAsync([party.HostUserId], ct);
        return new PartyPreviewDto(names.GetValueOrDefault(party.HostUserId, ""), party.Status, party.Participants.Count);
    }

    /// <summary>A user joins with their account (again = same participant); a visitor needs a guest name.</summary>
    public async Task<PartyJoinResult> JoinAsync(string code, Guid? userId, string? guestName, CancellationToken ct)
    {
        var party = await FindAsync(code, ct);
        var participant = userId is { } id
            ? party.JoinUser(id, Now)
            : party.JoinGuest(guestName ?? "", Now);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        // The same user or guest name joined at the same instant and was saved first; the unique index stopped
        // this one. Answer as if this request had come after it.
        catch (DbUpdateException)
        {
            var stored = await db.PartyParticipants
                .Where(p => p.PartyId == party.Id
                    && (participant.IsGuest ? p.GuestName == participant.GuestName : p.UserId == participant.UserId))
                .Select(p => (Guid?)p.Id)
                .SingleOrDefaultAsync(ct);
            if (stored is null)
                throw; // a different database problem: stays a 500
            if (participant.IsGuest)
                throw new ConflictException("Someone in the party already uses this name.");

            return new PartyJoinResult(party.Id, stored.Value, IsGuest: false);
        }

        await notifier.PartyChangedAsync(party.Id, ct);
        return new PartyJoinResult(party.Id, participant.Id, participant.IsGuest);
    }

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

        var decided = party.DecidedDishId is { } dishId
            ? await db.Dishes.Where(d => d.Id == dishId)
                .Select(d => new PartyDishDto(d.Id, d.NameAr!, d.ImageUrl))
                .SingleOrDefaultAsync(ct)
            : null;

        return new PartyDto(party.Code, party.Status, me.UserId == party.HostUserId, me.Id, participants, cart, decided);
    }

    /// <summary>
    /// Adds the caller's own line (D-59): a published dish, adding twice is nothing, at most
    /// PartyCartItem.MaxDishes different dishes. A registered user's add counts interest (D-43); a guest's does not.
    /// </summary>
    public async Task AddToCartAsync(string code, PartyCaller caller, Guid dishId, CancellationToken ct)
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

        db.PartyCartItems.Add(new PartyCartItem { PartyId = party.Id, DishId = dishId, ParticipantId = me.Id, AddedAtUtc = now });
        if (me.UserId is { } userId)
            await InterestCounter.CountAsync(db, userId, dishId, now, ct);
        try
        {
            await db.SaveChangesAsync(ct); // the line, the interest and the activity together
        }
        // The same person added the same dish at the same instant (a double click) and that one was saved, with
        // its interest. Nothing left to do.
        catch (DbUpdateException)
        {
            if (!await lines.AnyAsync(c => c.ParticipantId == me.Id && c.DishId == dishId, ct))
                throw; // a different database problem: stays a 500
            return;
        }
        await notifier.PartyChangedAsync(party.Id, ct);
    }

    /// <summary>Removes the caller's own line only; 404 when they have none for this dish.</summary>
    public async Task RemoveFromCartAsync(string code, PartyCaller caller, Guid dishId, CancellationToken ct)
    {
        var party = await FindAsync(code, ct);
        var me = FindMember(party, caller);
        party.Touch(Now);

        var line = await db.PartyCartItems.SingleOrDefaultAsync(
                c => c.PartyId == party.Id && c.ParticipantId == me.Id && c.DishId == dishId, ct)
            ?? throw new NotFoundException("You have not picked this dish.");

        db.PartyCartItems.Remove(line);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        // Removed by the same person at the same instant (a double click): the line is already gone.
        catch (DbUpdateConcurrencyException)
        {
            throw new NotFoundException("You have not picked this dish.");
        }
        await notifier.PartyChangedAsync(party.Id, ct);
    }

    /// <summary>
    /// "We'll eat it" (D-60): host only (403 otherwise); the dish must be in the party cart (400 otherwise).
    /// One MealLog (Source Party) for every registered participant; guests get nothing; personal carts stay.
    /// The party becomes Decided and closes. No undo.
    /// </summary>
    public async Task DecideAsync(string code, PartyCaller caller, Guid dishId, CancellationToken ct)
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
    }

    /// <summary>The host closes the party without a decision (D-57); nothing is logged.</summary>
    public async Task EndAsync(string code, PartyCaller caller, CancellationToken ct)
    {
        var party = await FindHostAsync(code, caller, ct);
        party.End(Now);
        await db.SaveChangesAsync(ct);
        await notifier.PartyChangedAsync(party.Id, ct);
    }

    /// <summary>For the hub (D-62): the party id when the caller is a member; same errors as GetAsync.</summary>
    public async Task<Guid> WatchAsync(string code, PartyCaller caller, CancellationToken ct)
    {
        var party = await FindAsync(code, ct);
        FindMember(party, caller);
        return party.Id;
    }

    /// <summary>The party with its participants; a party left for 3 h is closed here (D-61).</summary>
    private async Task<Party> FindAsync(string code, CancellationToken ct)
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
    }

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
