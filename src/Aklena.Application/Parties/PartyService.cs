using Aklena.Application.Abstractions;
using Aklena.Application.Common;
using Aklena.Application.Parties.Dtos;
using Aklena.Domain.Catalog;
using Aklena.Domain.Parties;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Parties;

/// <summary>Starting, joining and reading a party (D-56..D-61).</summary>
public class PartyService(IAppDbContext db, IUserDirectory users, TimeProvider time)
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

        await db.SaveChangesAsync(ct);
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

    /// <summary>The party with its participants; a party left for 3 h is closed here (D-61).</summary>
    private async Task<Party> FindAsync(string code, CancellationToken ct)
    {
        var party = await db.Parties.Include(p => p.Participants).SingleOrDefaultAsync(p => p.Code == code, ct);

        // The database compares text without case, but a code is case-sensitive.
        if (party is null || !string.Equals(party.Code, code, StringComparison.Ordinal))
            throw new NotFoundException("Party not found.");

        if (party.CloseIfInactive(Now))
            await db.SaveChangesAsync(ct);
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
