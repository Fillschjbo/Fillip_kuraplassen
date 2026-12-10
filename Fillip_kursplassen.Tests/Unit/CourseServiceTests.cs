using Fillip_kursplassen.Dtos;
using Fillip_kursplassen.Entities;
using Fillip_kursplassen.Errors;
using Fillip_kursplassen.Services;
using Fillip_kursplassen.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace Fillip_kursplassen.Tests.Unit;

public class CourseServiceTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    private readonly TestDatabase _database = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(Now));
    private readonly User _owner = TestDatabase.NewUser(UserRole.Instructor, "Ida");
    private readonly User _otherInstructor = TestDatabase.NewUser(UserRole.Instructor, "Emil");
    private readonly User _participant = TestDatabase.NewUser(UserRole.Participant, "Omar");
    private readonly Course _course;

    public CourseServiceTests()
    {
        _course = TestDatabase.NewCourse(_owner.Id, Now.AddDays(10), capacity: 5);
        using var db = _database.CreateContext();
        db.Users.AddRange(_owner, _otherInstructor, _participant);
        db.Courses.Add(_course);
        db.SaveChanges();
    }

    public void Dispose() => _database.Dispose();

    private CourseService CreateService(Fillip_kursplassen.Data.KursplassenDbContext db)
        => new(db, _time, NullLogger<CourseService>.Instance);

    private static CourseRequest Request(int capacity = 5) => new(
        "Oppdatert kurs", "Ny beskrivelse", Now.AddDays(10), Now.AddDays(10).AddHours(3), "Bergen", capacity,
        CourseStatus.Published);

    private async Task AddActiveRegistrationAsync()
    {
        await using var db = _database.CreateContext();
        db.Registrations.Add(TestDatabase.NewActiveRegistration(_course.Id, _participant.Id));
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Update_course_owned_by_another_instructor_throws_forbidden()
    {
        await using var db = _database.CreateContext();
        await Assert.ThrowsAsync<ForbiddenException>(
            () => CreateService(db).UpdateAsync(_course.Id, _otherInstructor.Id, Request()));
    }

    [Fact]
    public async Task Update_capacity_below_active_registrations_throws_conflict()
    {
        await AddActiveRegistrationAsync();
        await using var db = _database.CreateContext();
        await Assert.ThrowsAsync<ConflictException>(
            () => CreateService(db).UpdateAsync(_course.Id, _owner.Id, Request(capacity: 0)));
    }

    [Fact]
    public async Task Delete_course_with_active_registrations_throws_conflict()
    {
        await AddActiveRegistrationAsync();
        await using var db = _database.CreateContext();
        await Assert.ThrowsAsync<ConflictException>(() => CreateService(db).DeleteAsync(_course.Id, _owner.Id));
    }

    [Fact]
    public async Task Draft_course_is_hidden_from_everyone_but_the_owner()
    {
        var draft = TestDatabase.NewCourse(_owner.Id, Now.AddDays(3), status: CourseStatus.Draft);
        await using (var seed = _database.CreateContext())
        {
            seed.Courses.Add(draft);
            await seed.SaveChangesAsync();
        }

        await using var db = _database.CreateContext();
        var service = CreateService(db);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetByIdAsync(draft.Id, _participant.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetByIdAsync(draft.Id, null));
        var asOwner = await service.GetByIdAsync(draft.Id, _owner.Id);
        Assert.Equal(CourseStatus.Draft, asOwner.Status);
    }

    [Fact]
    public async Task Published_list_shows_available_spots_and_skips_started_courses()
    {
        var started = TestDatabase.NewCourse(_owner.Id, Now.AddDays(-1));
        await using (var seed = _database.CreateContext())
        {
            seed.Courses.Add(started);
            await seed.SaveChangesAsync();
        }
        await AddActiveRegistrationAsync();

        await using var db = _database.CreateContext();
        var list = await CreateService(db).GetPublishedUpcomingAsync();

        var only = Assert.Single(list);
        Assert.Equal(_course.Id, only.Id);
        Assert.Equal(4, only.AvailableSpots);
    }
}
