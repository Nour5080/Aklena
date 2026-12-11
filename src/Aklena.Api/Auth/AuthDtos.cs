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

public record LoginResponse(string AccessToken, DateTime ExpiresAtUtc);
