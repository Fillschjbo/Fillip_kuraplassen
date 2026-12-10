using System.ComponentModel.DataAnnotations;

namespace Fillip_kursplassen.Dtos;

/// <summary>Request body for creating a participant account. There is no role field: the system sets the role.</summary>
/// <param name="Email">The user's email address. Stored in lowercase.</param>
/// <param name="Password">The password, 8 to 100 characters. Only a hash is stored.</param>
/// <param name="DisplayName">The name shown to others, 1 to 120 characters.</param>
public record RegisterRequest(
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(100, MinimumLength = 8)] string Password,
    [Required, StringLength(120, MinimumLength = 1)] string DisplayName);

/// <summary>Request body for logging in.</summary>
/// <param name="Email">The user's email address.</param>
/// <param name="Password">The user's password.</param>
public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

/// <summary>Returned after a successful register or login. Never contains the password hash.</summary>
/// <param name="Token">The JWT to send as "Authorization: Bearer {token}".</param>
/// <param name="ExpiresAtUtc">When the token expires (UTC).</param>
/// <param name="UserId">The id of the user.</param>
/// <param name="DisplayName">The user's display name.</param>
/// <param name="Role">The user's role: Participant or Instructor.</param>
public record AuthResponse(
    string Token,
    DateTime ExpiresAtUtc,
    Guid UserId,
    string DisplayName,
    string Role);
