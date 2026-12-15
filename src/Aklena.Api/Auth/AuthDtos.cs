using System.ComponentModel.DataAnnotations;

namespace Aklena.Api.Auth;

public record RegisterRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MinLength(AuthSetup.MinPasswordLength), MaxLength(128)] string Password,
    [Required, MaxLength(100)] string DisplayName);

public record RegisterResponse(Guid UserId);

public record LoginRequest(
    [Required, MaxLength(256)] string Email,
    [Required, MaxLength(128)] string Password);

/// <param name="NewPassword">The same rules as when registering.</param>
public record ChangePasswordRequest(
    [Required, MaxLength(128)] string CurrentPassword,
    [Required, MinLength(AuthSetup.MinPasswordLength), MaxLength(128)] string NewPassword);

/// <summary>Answers a login, and a changed password: both start a session.</summary>
public record LoginResponse(string AccessToken, DateTime ExpiresAtUtc);
