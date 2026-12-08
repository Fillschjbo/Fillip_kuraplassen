using System.ComponentModel.DataAnnotations;
using Fillip_kursplassen.Entities;

namespace Fillip_kursplassen.Dtos;

public record CourseRequest(
    [Required, StringLength(180)] string Title,
    [Required] string Description,
    [Required] DateTime? StartsAtUtc,
    [Required] DateTime? EndsAtUtc,
    [Required, StringLength(180)] string Location,
    [Range(1, 10_000)] int Capacity,
    CourseStatus? Status) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartsAtUtc is not null && EndsAtUtc is not null && EndsAtUtc <= StartsAtUtc)
        {
            yield return new ValidationResult(
                "EndsAtUtc must be after StartsAtUtc.",
                new[] { nameof(EndsAtUtc) });
        }
    }
}

public record CourseSummaryResponse(
    Guid Id,
    string Title,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    string Location,
    int Capacity,
    int AvailableSpots);

public record CourseDetailsResponse(
    Guid Id,
    string Title,
    string Description,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    string Location,
    CourseStatus Status,
    string InstructorName,
    int Capacity,
    int ActiveRegistrations,
    int AvailableSpots,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
