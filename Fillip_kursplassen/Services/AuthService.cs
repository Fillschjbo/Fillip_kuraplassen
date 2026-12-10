using Fillip_kursplassen.Data;
using Fillip_kursplassen.Dtos;
using Fillip_kursplassen.Entities;
using Fillip_kursplassen.Errors;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Fillip_kursplassen.Services;

/// <summary>Creates accounts and logs users in.</summary>
public interface IAuthService
{
    /// <summary>Creates a participant account with a hashed password and returns a JWT.</summary>
    /// <param name="request">Email, password and display name.</param>
    /// <exception cref="Fillip_kursplassen.Errors.ConflictException">The email is already registered.</exception>
    Task<AuthResponse> RegisterAsync(RegisterRequest request);

    /// <summary>Verifies email and password and returns a JWT.</summary>
    /// <param name="request">Email and password.</param>
    /// <exception cref="Fillip_kursplassen.Errors.UnauthorizedException">The email is unknown or the password is wrong.</exception>
    Task<AuthResponse> LoginAsync(LoginRequest request);
}

public class AuthService(
    KursplassenDbContext db,
    IPasswordHasher<User> hasher,
    ITokenService tokenService,
    ILogger<AuthService> logger) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var email = NormalizeEmail(request.Email);

        if (await db.Users.AnyAsync(u => u.Email == email))
            throw new ConflictException("Email is already registered.");

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            DisplayName = request.DisplayName.Trim(),
            Role = UserRole.Participant, // set by the system, never from the request
            CreatedAtUtc = DateTime.UtcNow
        };
        user.PasswordHash = hasher.HashPassword(user, request.Password);

        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Two simultaneous registrations with the same email: the unique index wins.
            throw new ConflictException("Email is already registered.");
        }

        // Structured logging: user id only, never password, hash or token.
        logger.LogInformation("User {UserId} registered", user.Id);

        return CreateResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var email = NormalizeEmail(request.Email);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);

        // Same message for "unknown email" and "wrong password" to prevent user enumeration.
        if (user is null ||
            hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            logger.LogWarning("Failed login attempt");
            throw new UnauthorizedException("Invalid email or password.");
        }

        logger.LogInformation("User {UserId} logged in", user.Id);
        return CreateResponse(user);
    }

    private AuthResponse CreateResponse(User user)
    {
        var (token, expires) = tokenService.CreateToken(user);
        return new AuthResponse(token, expires, user.Id, user.DisplayName, user.Role.ToString());
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
