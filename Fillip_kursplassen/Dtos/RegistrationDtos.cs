namespace Fillip_kursplassen.Dtos;

/// <summary>A participant's registration with information about the course.</summary>
/// <param name="Id">The id of the registration.</param>
/// <param name="CourseId">The id of the course.</param>
/// <param name="CourseTitle">The title of the course.</param>
/// <param name="CourseStartsAtUtc">When the course starts (UTC).</param>
/// <param name="CourseEndsAtUtc">When the course ends (UTC).</param>
/// <param name="CourseLocation">Where the course is held.</param>
/// <param name="RegisteredAtUtc">When the participant registered (UTC).</param>
/// <param name="CancelledAtUtc">When the registration was cancelled (UTC), or null if it is active.</param>
/// <param name="IsActive">True if the registration has not been cancelled.</param>
public record RegistrationResponse(
    Guid Id,
    Guid CourseId,
    string CourseTitle,
    DateTime CourseStartsAtUtc,
    DateTime CourseEndsAtUtc,
    string CourseLocation,
    DateTime RegisteredAtUtc,
    DateTime? CancelledAtUtc,
    bool IsActive);
