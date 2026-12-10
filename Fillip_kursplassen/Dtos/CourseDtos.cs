using System.ComponentModel.DataAnnotations;
using Fillip_kursplassen.Entities;

namespace Fillip_kursplassen.Dtos;

/// <summary>Request body for creating or updating a course.</summary>
/// <param name="Title">The course title, 1 to 180 characters.</param>
/// <param name="Description">A description of the course.</param>
/// <param name="StartsAtUtc">When the course starts (UTC).</param>
/// <param name="EndsAtUtc">When the course ends (UTC). Must be after the start time.</param>
/// <param name="Location">Where the course is held, 1 to 180 characters.</param>
/// <param name="Capacity">The number of spots, from 1 to 10 000.</param>
/// <param name="Status">Draft, Published or Cancelled. Optional: new courses default to Draft, and updates keep the current status.</param>
public record CourseRequest(
    [Required, StringLength(180)] string Title,
    [Required] string Description,
    [Required] DateTime? StartsAtUtc,
    [Required] DateTime? EndsAtUtc,
    [Required, StringLength(180)] string Location,
    [Range(1, 10_000)] int Capacity,
    CourseStatus? Status) : IValidatableObject
{
    /// <summary>Checks that the course ends after it starts.</summary>
    /// <param name="validationContext">The validation context.</param>
    /// <returns>A validation error for EndsAtUtc if the end time is not after the start time.</returns>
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

/// <summary>A course in the public course list.</summary>
/// <param name="Id">The id of the course.</param>
/// <param name="Title">The course title.</param>
/// <param name="StartsAtUtc">When the course starts (UTC).</param>
/// <param name="EndsAtUtc">When the course ends (UTC).</param>
/// <param name="Location">Where the course is held.</param>
/// <param name="Capacity">The total number of spots.</param>
/// <param name="AvailableSpots">Spots left: capacity minus active registrations.</param>
public record CourseSummaryResponse(
    Guid Id,
    string Title,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    string Location,
    int Capacity,
    int AvailableSpots);

/// <summary>Full details of a course. Contains no sensitive information about users.</summary>
/// <param name="Id">The id of the course.</param>
/// <param name="Title">The course title.</param>
/// <param name="Description">A description of the course.</param>
/// <param name="StartsAtUtc">When the course starts (UTC).</param>
/// <param name="EndsAtUtc">When the course ends (UTC).</param>
/// <param name="Location">Where the course is held.</param>
/// <param name="Status">Draft, Published or Cancelled.</param>
/// <param name="InstructorName">The display name of the instructor who owns the course.</param>
/// <param name="Capacity">The total number of spots.</param>
/// <param name="ActiveRegistrations">The number of registrations that are not cancelled.</param>
/// <param name="AvailableSpots">Spots left: capacity minus active registrations.</param>
/// <param name="CreatedAtUtc">When the course was created (UTC).</param>
/// <param name="UpdatedAtUtc">When the course was last changed (UTC).</param>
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
