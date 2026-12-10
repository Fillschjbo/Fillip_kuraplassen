using Fillip_kursplassen.Data;
using Fillip_kursplassen.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Fillip_kursplassen.Tests.TestSupport;

public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<KursplassenDbContext> _options;

    public TestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _options = new DbContextOptionsBuilder<KursplassenDbContext>().UseSqlite(_connection).Options;
        using var db = CreateContext();
        db.Database.EnsureCreated();
    }

    public KursplassenDbContext CreateContext() => new SqliteKursplassenDbContext(_options);

    public void Dispose() => _connection.Dispose();

    public static User NewUser(UserRole role, string name = "Test User") => new()
    {
        Id = Guid.NewGuid(),
        Email = $"{Guid.NewGuid():N}@test.no",
        PasswordHash = "hash",
        DisplayName = name,
        Role = role,
        CreatedAtUtc = DateTime.UtcNow
    };

    public static Course NewCourse(Guid ownerId, DateTime startsAtUtc, int capacity = 10,
        CourseStatus status = CourseStatus.Published) => new()
    {
        Id = Guid.NewGuid(),
        OwnerUserId = ownerId,
        Title = "Testkurs",
        Description = "Beskrivelse",
        StartsAtUtc = startsAtUtc,
        EndsAtUtc = startsAtUtc.AddHours(3),
        Location = "Oslo",
        Capacity = capacity,
        Status = status,
        CreatedAtUtc = DateTime.UtcNow,
        UpdatedAtUtc = DateTime.UtcNow
    };

    public static Registration NewActiveRegistration(Guid courseId, Guid participantId) => new()
    {
        Id = Guid.NewGuid(),
        CourseId = courseId,
        ParticipantUserId = participantId,
        ActiveParticipantUserId = participantId,
        RegisteredAtUtc = DateTime.UtcNow
    };
}
