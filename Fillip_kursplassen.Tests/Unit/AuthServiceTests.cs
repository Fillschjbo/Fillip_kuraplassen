using Fillip_kursplassen.Dtos;
using Fillip_kursplassen.Entities;
using Fillip_kursplassen.Errors;
using Fillip_kursplassen.Services;
using Fillip_kursplassen.Tests.TestSupport;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Fillip_kursplassen.Tests.Unit;

public class AuthServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly Mock<IPasswordHasher<User>> _hasher = new();
    private readonly Mock<ITokenService> _tokens = new();
    private readonly DateTime _expires = new(2026, 12, 10, 13, 0, 0, DateTimeKind.Utc);

    public AuthServiceTests()
    {
        _hasher.Setup(h => h.HashPassword(It.IsAny<User>(), It.IsAny<string>())).Returns("hashed-password");
        _tokens.Setup(t => t.CreateToken(It.IsAny<User>())).Returns(("fake-jwt", _expires));
    }

    public void Dispose() => _database.Dispose();

    private AuthService CreateService(Fillip_kursplassen.Data.KursplassenDbContext db)
        => new(db, _hasher.Object, _tokens.Object, NullLogger<AuthService>.Instance);

    [Fact]
    public async Task Register_creates_participant_with_hashed_password_and_returns_token()
    {
        await using var db = _database.CreateContext();
        var service = CreateService(db);

        var response = await service.RegisterAsync(new RegisterRequest("  Ola@Test.NO ", "Passord123!", " Ola "));

        Assert.Equal("fake-jwt", response.Token);
        Assert.Equal(_expires, response.ExpiresAtUtc);
        Assert.Equal("Participant", response.Role);
        Assert.Equal("Ola", response.DisplayName);

        await using var verify = _database.CreateContext();
        var saved = await verify.Users.SingleAsync();
        Assert.Equal("ola@test.no", saved.Email);
        Assert.Equal("hashed-password", saved.PasswordHash);
        Assert.Equal(UserRole.Participant, saved.Role);
        _hasher.Verify(h => h.HashPassword(It.IsAny<User>(), "Passord123!"), Times.Once);
    }

    [Fact]
    public async Task Register_with_existing_email_throws_conflict()
    {
        await using (var seed = _database.CreateContext())
        {
            var existing = TestDatabase.NewUser(UserRole.Participant);
            existing.Email = "kari@test.no";
            seed.Users.Add(existing);
            await seed.SaveChangesAsync();
        }

        await using var db = _database.CreateContext();
        var service = CreateService(db);

        await Assert.ThrowsAsync<ConflictException>(
            () => service.RegisterAsync(new RegisterRequest("KARI@test.no", "Passord123!", "Kari")));
        _tokens.Verify(t => t.CreateToken(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task Login_with_wrong_password_throws_unauthorized_and_issues_no_token()
    {
        await using (var seed = _database.CreateContext())
        {
            var user = TestDatabase.NewUser(UserRole.Participant);
            user.Email = "per@test.no";
            seed.Users.Add(user);
            await seed.SaveChangesAsync();
        }
        _hasher.Setup(h => h.VerifyHashedPassword(It.IsAny<User>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(PasswordVerificationResult.Failed);

        await using var db = _database.CreateContext();
        var service = CreateService(db);

        await Assert.ThrowsAsync<UnauthorizedException>(
            () => service.LoginAsync(new LoginRequest("per@test.no", "FeilPassord")));
        _tokens.Verify(t => t.CreateToken(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task Login_with_unknown_email_throws_unauthorized()
    {
        await using var db = _database.CreateContext();
        var service = CreateService(db);

        await Assert.ThrowsAsync<UnauthorizedException>(
            () => service.LoginAsync(new LoginRequest("finnes.ikke@test.no", "Passord123!")));
        _hasher.Verify(h => h.VerifyHashedPassword(It.IsAny<User>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Login_with_correct_password_returns_token()
    {
        await using (var seed = _database.CreateContext())
        {
            var user = TestDatabase.NewUser(UserRole.Instructor, "Ida");
            user.Email = "ida@test.no";
            seed.Users.Add(user);
            await seed.SaveChangesAsync();
        }
        _hasher.Setup(h => h.VerifyHashedPassword(It.IsAny<User>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(PasswordVerificationResult.Success);

        await using var db = _database.CreateContext();
        var service = CreateService(db);

        var response = await service.LoginAsync(new LoginRequest("IDA@test.no", "Passord123!"));

        Assert.Equal("fake-jwt", response.Token);
        Assert.Equal("Instructor", response.Role);
    }
}
