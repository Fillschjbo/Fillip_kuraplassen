using System.Data;
using Fillip_kursplassen.Data;
using Fillip_kursplassen.Dtos;
using Fillip_kursplassen.Entities;
using Fillip_kursplassen.Errors;
using Microsoft.EntityFrameworkCore;

namespace Fillip_kursplassen.Services;

public interface IRegistrationService
{
    Task<RegistrationResponse> RegisterAsync(Guid courseId, Guid participantId);
    Task<IReadOnlyList<RegistrationResponse>> GetMineAsync(Guid participantId);
    Task CancelAsync(Guid registrationId, Guid participantId);
}

public class RegistrationService(
    KursplassenDbContext db,
    TimeProvider time,
    ILogger<RegistrationService> logger) : IRegistrationService
{
    /// <summary>
    /// Registers the participant on a course without ever overselling it (requirement 5).
    ///
    /// Two requests for the last spot could otherwise both count "1 spot left" and both insert.
    /// To prevent that, we lock the course row (SELECT ... FOR UPDATE) inside a transaction.
    /// The second request waits at the lock until the first one commits, and then sees the
    /// updated count. The UNIQUE index on (course_id, active_participant_user_id) is a second
    /// safety net against double registrations.
    /// </summary>
    public async Task<RegistrationResponse> RegisterAsync(Guid courseId, Guid participantId)
    {
        var now = time.GetUtcNow().UtcDateTime;

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

        var course = await LockCourseAsync(courseId);

        // Drafts are invisible to participants, so they look like "not found".
        if (course is null || course.Status == CourseStatus.Draft)
            throw new NotFoundException($"Course {courseId} was not found.");

        if (course.Status == CourseStatus.Cancelled)
            throw new ConflictException("The course is cancelled.");

        if (course.StartsAtUtc <= now)
            throw new ConflictException("The course has already started.");

        var alreadyRegistered = await db.Registrations
            .AnyAsync(r => r.CourseId == courseId && r.ActiveParticipantUserId == participantId);
        if (alreadyRegistered)
            throw new ConflictException("You already have an active registration on this course.");

        var active = await db.Registrations
            .CountAsync(r => r.CourseId == courseId && r.CancelledAtUtc == null);
        if (active >= course.Capacity)
            throw new ConflictException("The course is full.");

        var registration = new Registration
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            ParticipantUserId = participantId,
            ActiveParticipantUserId = participantId, // active -> set; cancelled -> null
            RegisteredAtUtc = now
        };
        db.Registrations.Add(registration);

        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException)
        {
            // The unique index rejected a second active registration.
            throw new ConflictException("You already have an active registration on this course.");
        }

        logger.LogInformation("User {UserId} registered for course {CourseId} ({RegistrationId})",
            participantId, courseId, registration.Id);

        return new RegistrationResponse(
            registration.Id, course.Id, course.Title, course.StartsAtUtc, course.EndsAtUtc, course.Location,
            registration.RegisteredAtUtc, null, true);
    }

    public async Task<IReadOnlyList<RegistrationResponse>> GetMineAsync(Guid participantId)
    {
        return await db.Registrations
            .AsNoTracking()
            .Where(r => r.ParticipantUserId == participantId) // only your own (requirement 7)
            .OrderBy(r => r.Course.StartsAtUtc)
            .Select(r => new RegistrationResponse(
                r.Id, r.CourseId, r.Course.Title, r.Course.StartsAtUtc, r.Course.EndsAtUtc, r.Course.Location,
                r.RegisteredAtUtc, r.CancelledAtUtc, r.CancelledAtUtc == null))
            .ToListAsync();
    }

    /// <summary>Cancels your own registration and frees the spot (requirement 7).</summary>
    public async Task CancelAsync(Guid registrationId, Guid participantId)
    {
        var registration = await db.Registrations.SingleOrDefaultAsync(r => r.Id == registrationId)
                           ?? throw new NotFoundException($"Registration {registrationId} was not found.");

        if (registration.ParticipantUserId != participantId)
        {
            logger.LogWarning("User {UserId} tried to cancel registration {RegistrationId} owned by someone else",
                participantId, registrationId);
            throw new ForbiddenException("You can only cancel your own registrations.");
        }

        if (registration.CancelledAtUtc is not null)
            throw new ConflictException("The registration is already cancelled.");

        registration.CancelledAtUtc = time.GetUtcNow().UtcDateTime;
        registration.ActiveParticipantUserId = null; // frees the unique index -> can register again

        await db.SaveChangesAsync();

        logger.LogInformation("User {UserId} cancelled registration {RegistrationId}", participantId, registrationId);
    }

    /// <summary>
    /// Row lock on MySQL. Other databases (e.g. SQLite in the integration tests) don't support
    /// FOR UPDATE, so there we fall back to a normal read.
    /// </summary>
    private async Task<Course?> LockCourseAsync(Guid courseId)
    {
        if (db.Database.IsMySql())
        {
            return await db.Courses
                .FromSqlInterpolated($"SELECT * FROM courses WHERE id = {courseId} FOR UPDATE")
                .SingleOrDefaultAsync();
        }

        return await db.Courses.SingleOrDefaultAsync(c => c.Id == courseId);
    }
}
