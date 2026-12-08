namespace Fillip_kursplassen.Dtos;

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
