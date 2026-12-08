using Fillip_kursplassen.Data;
using Fillip_kursplassen.Dtos;
using Fillip_kursplassen.Entities;
using Fillip_kursplassen.Errors;
using Microsoft.EntityFrameworkCore;

namespace Fillip_kursplassen.Services;

public interface ICourseService
{
    Task<IReadOnlyList<CourseSummaryResponse>> GetPublishedUpcomingAsync();
    Task<IReadOnlyList<CourseDetailsResponse>> GetOwnedAsync(Guid ownerId);
    Task<CourseDetailsResponse> GetByIdAsync(Guid courseId, Guid? currentUserId);
    Task<CourseDetailsResponse> CreateAsync(Guid ownerId, CourseRequest request);
    Task<CourseDetailsResponse> UpdateAsync(Guid courseId, Guid ownerId, CourseRequest request);
    Task DeleteAsync(Guid courseId, Guid ownerId);
}

public class CourseService(
    KursplassenDbContext db,
    TimeProvider time,
    ILogger<CourseService> logger) : ICourseService
{
    private DateTime UtcNow => time.GetUtcNow().UtcDateTime;

    /// <summary>Only published courses that haven't started yet (requirement 3).</summary>
    public async Task<IReadOnlyList<CourseSummaryResponse>> GetPublishedUpcomingAsync()
    {
        var now = UtcNow;
        return await db.Courses
            .AsNoTracking()
            .Where(c => c.Status == CourseStatus.Published && c.StartsAtUtc > now)
            .OrderBy(c => c.StartsAtUtc)
            .Select(c => new CourseSummaryResponse(
                c.Id, c.Title, c.StartsAtUtc, c.EndsAtUtc, c.Location, c.Capacity,
                c.Capacity - c.Registrations.Count(r => r.CancelledAtUtc == null)))
            .ToListAsync();
    }

    /// <summary>All courses the instructor owns, including drafts and cancelled ones.</summary>
    public async Task<IReadOnlyList<CourseDetailsResponse>> GetOwnedAsync(Guid ownerId)
    {
        return await db.Courses
            .AsNoTracking()
            .Where(c => c.OwnerUserId == ownerId)
            .OrderBy(c => c.StartsAtUtc)
            .Select(ToDetails)
            .ToListAsync();
    }

    /// <summary>
    /// Published courses are public. Drafts and cancelled courses are only visible to their owner;
    /// for everyone else they return 404, so we don't reveal that they exist.
    /// </summary>
    public async Task<CourseDetailsResponse> GetByIdAsync(Guid courseId, Guid? currentUserId)
    {
        var course = await db.Courses
            .AsNoTracking()
            .Where(c => c.Id == courseId)
            .Select(c => new { c.OwnerUserId, c.Status })
            .SingleOrDefaultAsync();

        if (course is null || (course.Status != CourseStatus.Published && course.OwnerUserId != currentUserId))
            throw new NotFoundException($"Course {courseId} was not found.");

        return await LoadDetailsAsync(courseId);
    }

    public async Task<CourseDetailsResponse> CreateAsync(Guid ownerId, CourseRequest request)
    {
        var now = UtcNow;
        var course = new Course
        {
            Id = Guid.NewGuid(),
            OwnerUserId = ownerId, // the logged-in instructor becomes the owner
            CreatedAtUtc = now
        };
        Apply(course, request, now);
        course.Status = request.Status ?? CourseStatus.Draft;

        db.Courses.Add(course);
        await db.SaveChangesAsync();

        logger.LogInformation("Instructor {UserId} created course {CourseId}", ownerId, course.Id);
        return await LoadDetailsAsync(course.Id);
    }

    public async Task<CourseDetailsResponse> UpdateAsync(Guid courseId, Guid ownerId, CourseRequest request)
    {
        var course = await GetOwnedCourseAsync(courseId, ownerId);

        // Capacity can't go below the number of people already registered.
        var active = await CountActiveRegistrationsAsync(courseId);
        if (request.Capacity < active)
            throw new ConflictException(
                $"Capacity can't be lower than the number of active registrations ({active}).");

        Apply(course, request, UtcNow);
        if (request.Status is not null)
            course.Status = request.Status.Value;

        await db.SaveChangesAsync();

        logger.LogInformation("Instructor {UserId} updated course {CourseId}", ownerId, courseId);
        return await LoadDetailsAsync(courseId);
    }

    /// <summary>Only allowed when there are no active registrations (requirement 7).</summary>
    public async Task DeleteAsync(Guid courseId, Guid ownerId)
    {
        var course = await GetOwnedCourseAsync(courseId, ownerId);

        var active = await CountActiveRegistrationsAsync(courseId);
        if (active > 0)
            throw new ConflictException(
                $"Course has {active} active registration(s) and can't be deleted.");

        // Cancelled registrations are history rows and are removed by the cascade.
        db.Courses.Remove(course);
        await db.SaveChangesAsync();

        logger.LogInformation("Instructor {UserId} deleted course {CourseId}", ownerId, courseId);
    }

    // ---------- helpers ----------

    /// <summary>404 if the course doesn't exist, 403 if it belongs to another instructor.</summary>
    private async Task<Course> GetOwnedCourseAsync(Guid courseId, Guid ownerId)
    {
        var course = await db.Courses.SingleOrDefaultAsync(c => c.Id == courseId)
                     ?? throw new NotFoundException($"Course {courseId} was not found.");

        if (course.OwnerUserId != ownerId)
        {
            logger.LogWarning("User {UserId} tried to modify course {CourseId} owned by someone else",
                ownerId, courseId);
            throw new ForbiddenException("You can only change courses you own.");
        }

        return course;
    }

    private Task<int> CountActiveRegistrationsAsync(Guid courseId)
        => db.Registrations.CountAsync(r => r.CourseId == courseId && r.CancelledAtUtc == null);

    private static void Apply(Course course, CourseRequest request, DateTime now)
    {
        course.Title = request.Title.Trim();
        course.Description = request.Description.Trim();
        course.StartsAtUtc = DateTime.SpecifyKind(request.StartsAtUtc!.Value.ToUniversalTime(), DateTimeKind.Utc);
        course.EndsAtUtc = DateTime.SpecifyKind(request.EndsAtUtc!.Value.ToUniversalTime(), DateTimeKind.Utc);
        course.Location = request.Location.Trim();
        course.Capacity = request.Capacity;
        course.UpdatedAtUtc = now;
    }

    private Task<CourseDetailsResponse> LoadDetailsAsync(Guid courseId)
        => db.Courses.AsNoTracking().Where(c => c.Id == courseId).Select(ToDetails).SingleAsync();

    // Projection: EF Core translates this to one SQL query with a COUNT subquery.
    private static readonly System.Linq.Expressions.Expression<Func<Course, CourseDetailsResponse>> ToDetails =
        c => new CourseDetailsResponse(
            c.Id, c.Title, c.Description, c.StartsAtUtc, c.EndsAtUtc, c.Location, c.Status,
            c.Owner.DisplayName,
            c.Capacity,
            c.Registrations.Count(r => r.CancelledAtUtc == null),
            c.Capacity - c.Registrations.Count(r => r.CancelledAtUtc == null),
            c.CreatedAtUtc, c.UpdatedAtUtc);
}
