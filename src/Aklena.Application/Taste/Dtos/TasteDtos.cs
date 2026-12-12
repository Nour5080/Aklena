using System.ComponentModel.DataAnnotations;
using Aklena.Domain.Taste;

namespace Aklena.Application.Taste.Dtos;

/// <param name="Liked">true = like, false = dislike. Required: bool? lets a missing value become a 400.</param>
public record SetReactionRequest([Required] bool? Liked);

public record SettingsDto(int CooldownDays);

public record UpdateSettingsRequest(
    [Required, Range(UserSettings.MinCooldownDays, UserSettings.MaxCooldownDays)] int? CooldownDays);
