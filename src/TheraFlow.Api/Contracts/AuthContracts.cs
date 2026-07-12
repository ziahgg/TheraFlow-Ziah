using System.ComponentModel.DataAnnotations;

namespace TheraFlow.Api.Contracts;

public record RegisterRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(8)] string Password,
    [Required] string DisplayName,
    [Required] string Role);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public record AuthResponse(string Token, DateTime ExpiresAtUtc, Guid UserId, string Email, IReadOnlyList<string> Roles);

/// <summary>Returned by GET /api/auth/me — reflects the caller's current identity/roles without
/// issuing a new token. The frontend calls this on reload to validate a persisted token is still
/// valid and to (re)hydrate user state, rather than trusting a possibly-stale decoded JWT.</summary>
public record MeResponse(Guid UserId, string Email, string DisplayName, IReadOnlyList<string> Roles);
