using System.ComponentModel.DataAnnotations;

namespace Fillip_kursplassen.Dtos;

// No Role field: the system always decides the role (functional requirement 1).
public record RegisterRequest(
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(100, MinimumLength = 8)] string Password,
    [Required, StringLength(120, MinimumLength = 1)] string DisplayName);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

// Never contains PasswordHash.
public record AuthResponse(
    string Token,
    DateTime ExpiresAtUtc,
    Guid UserId,
    string DisplayName,
    string Role);
