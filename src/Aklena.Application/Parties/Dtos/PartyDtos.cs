using System.ComponentModel.DataAnnotations;
using Aklena.Domain.Parties;

namespace Aklena.Application.Parties.Dtos;

/// <param name="Created">false when the host already had an open party and got it back (D-57).</param>
public record PartyStartResult(string Code, bool Created);

public record PartyStartedDto(string Code);

public record HubTokenDto(string Token);

/// <summary>What anyone with the link sees before joining: no names except the host's display name.</summary>
public record PartyPreviewDto(string HostName, PartyStatus Status, int ParticipantCount, bool JoinLocked);

/// <param name="GuestName">Only for visitors; a logged-in user joins with their account and this is ignored.</param>
public record JoinPartyRequest([StringLength(100)] string? GuestName);

/// <param name="DishId">Required: Guid? lets a missing value become a 400.</param>
public record DecidePartyRequest([Required] Guid? DishId);

public record PartyJoinResult(Guid PartyId, Guid ParticipantId, bool IsGuest);

/// <param name="GuestToken">Only for guests: send it as "Bearer" on the party endpoints (D-58).</param>
public record JoinedPartyDto(Guid ParticipantId, string? GuestToken, DateTime? GuestTokenExpiresAtUtc);

/// <summary>The party as one member sees it. Names only, never emails.</summary>
public record PartyDto(
    string Code,
    PartyStatus Status,
    bool JoinLocked,
    bool IsHost,
    Guid MyParticipantId,
    IReadOnlyList<PartyParticipantDto> Participants,
    IReadOnlyList<PartyCartLineDto> Cart,
    PartyDishDto? DecidedDish);

public record PartyParticipantDto(Guid Id, string Name, bool IsGuest, bool IsHost);

/// <param name="Count">How many participants added this dish (D-59).</param>
/// <param name="AddedBy">Participant ids, oldest add first; names are in Participants.</param>
public record PartyCartLineDto(Guid DishId, string NameAr, string? ImageUrl, int Count, IReadOnlyList<Guid> AddedBy, bool AddedByMe);

public record PartyDishDto(Guid DishId, string NameAr, string? ImageUrl);
