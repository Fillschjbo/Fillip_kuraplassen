using Fillip_kursplassen.Entities;
using Fillip_kursplassen.Errors;
using Fillip_kursplassen.Services;
using Fillip_kursplassen.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace Fillip_kursplassen.Tests.Unit;

public class RegistrationServiceTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    private readonly TestDatabase _database = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(Now));
    private readonly User _instructor = TestDatabase.NewUser(UserRole.Instructor, "Ida");
    private readonly User _participant = TestDatabase.NewUser(UserRole.Participant, "Omar");
    private readonly User _otherParticipant = TestDatabase.NewUser(UserRole.Participant, "Nora");

    public RegistrationServiceTests()
    {
        using var db = _database.CreateContext();
        db.Users.AddRange(_instructor, _participant, _otherParticipant);
        db.SaveChanges();
    }

    public void Dispose() => _database.Dispose();

    private RegistrationService CreateService(Fillip_kursplassen.Data.KursplassenDbContext db)
        => new(db, _time, NullLogger<RegistrationService>.Instance);

    private async Task<Course> AddCourseAsync(DateTime startsAtUtc, int capacity = 10,
        CourseStatus status = CourseStatus.Published)
    {
        await using var db = _database.CreateContext();
        var course = TestDatabase.NewCourse(_instructor.Id, startsAtUtc, capacity, status);
        db.Courses.Add(course);
        await db.SaveChangesAsync();
        return course;
    }

    [Fact]
    public async Task Register_on_open_course_creates_active_registration()
    {
        var course = await AddCourseAsync(Now.AddDays(5));
        await using var db = _database.CreateContext();

        var result = await CreateService(db).RegisterAsync(course.Id, _participant.Id);

        Assert.True(result.IsActive);
        Assert.Equal(Now, result.RegisteredAtUtc);
        Assert.Equal(1, await db.Registrations.CountAsync(r => r.CourseId == course.Id));
    }

    [Fact]
    public async Task Register_on_full_course_throws_conflict()
    {
        var course = await AddCourseAsync(Now.AddDays(5), capacity: 1);
        await using (var seed = _database.CreateContext())
        {
            seed.Registrations.Add(TestDatabase.NewActiveRegistration(course.Id, _otherParticipant.Id));
            await seed.SaveChangesAsync();
        }

        await using var db = _database.CreateContext();
        var ex = await Assert.ThrowsAsync<ConflictException>(
            () => CreateService(db).RegisterAsync(course.Id, _participant.Id));
        Assert.Equal("The course is full.", ex.Message);
    }

    [Fact]
    public async Task Register_on_course_that_has_started_throws_conflict()
    {
        var course = await AddCourseAsync(Now.AddDays(1));
        _time.Advance(TimeSpan.FromDays(2));

        await using var db = _database.CreateContext();
        var ex = await Assert.ThrowsAsync<ConflictException>(
            () => CreateService(db).RegisterAsync(course.Id, _participant.Id));
        Assert.Equal("The course has already started.", ex.Message);
    }

    [Fact]
    public async Task Register_on_draft_course_throws_not_found()
    {
        var course = await AddCourseAsync(Now.AddDays(5), status: CourseStatus.Draft);

        await using var db = _database.CreateContext();
        await Assert.ThrowsAsync<NotFoundException>(
            () => CreateService(db).RegisterAsync(course.Id, _participant.Id));
    }

    [Fact]
    public async Task Register_twice_on_same_course_throws_conflict()
    {
        var course = await AddCourseAsync(Now.AddDays(5));
        await using (var first = _database.CreateContext())
            await CreateService(first).RegisterAsync(course.Id, _participant.Id);

        await using var db = _database.CreateContext();
        var ex = await Assert.ThrowsAsync<ConflictException>(
            () => CreateService(db).RegisterAsync(course.Id, _participant.Id));
        Assert.Contains("already have an active registration", ex.Message);
    }

    [Fact]
    public async Task Cancel_someone_elses_registration_throws_forbidden()
    {
        var course = await AddCourseAsync(Now.AddDays(5));
        var registration = TestDatabase.NewActiveRegistration(course.Id, _otherParticipant.Id);
        await using (var seed = _database.CreateContext())
        {
            seed.Registrations.Add(registration);
            await seed.SaveChangesAsync();
        }

        await using var db = _database.CreateContext();
        await Assert.ThrowsAsync<ForbiddenException>(
            () => CreateService(db).CancelAsync(registration.Id, _participant.Id));
    }

    [Fact]
    public async Task Cancel_frees_the_spot_so_the_participant_can_register_again()
    {
        var course = await AddCourseAsync(Now.AddDays(5), capacity: 1);
        Guid registrationId;
        await using (var first = _database.CreateContext())
            registrationId = (await CreateService(first).RegisterAsync(course.Id, _participant.Id)).Id;

        await using (var cancel = _database.CreateContext())
            await CreateService(cancel).CancelAsync(registrationId, _participant.Id);

        await using var db = _database.CreateContext();
        var cancelled = await db.Registrations.SingleAsync(r => r.Id == registrationId);
        Assert.Equal(Now, cancelled.CancelledAtUtc);
        Assert.Null(cancelled.ActiveParticipantUserId);

        var again = await CreateService(db).RegisterAsync(course.Id, _participant.Id);
        Assert.True(again.IsActive);
    }
}
