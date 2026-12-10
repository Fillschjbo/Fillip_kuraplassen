using Fillip_kursplassen.Dtos;
using Fillip_kursplassen.Extensions;
using Fillip_kursplassen.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fillip_kursplassen.Controllers;

/// <summary>
/// The course catalog. Anyone can read published courses. Only instructors can create courses,
/// and only the owner of a course (CourseOwner) can change or delete it.
/// </summary>
[ApiController]
[Route("api/courses")]
[Produces("application/json")]
public class CoursesController(ICourseService courseService) : ControllerBase
{
    /// <summary>Lists published courses that have not started yet.</summary>
    /// <returns>The courses ordered by start time, with available spots.</returns>
    /// <response code="200">The list of upcoming published courses.</response>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyList<CourseSummaryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CourseSummaryResponse>>> GetAll()
        => Ok(await courseService.GetPublishedUpcomingAsync());

    /// <summary>Lists every course the logged-in instructor owns, including drafts and cancelled courses.</summary>
    /// <returns>The instructor's own courses.</returns>
    /// <response code="200">The instructor's courses.</response>
    /// <response code="401">Missing or invalid token.</response>
    /// <response code="403">The user is not an instructor.</response>
    [HttpGet("mine")]
    [Authorize(Roles = "Instructor")]
    [ProducesResponseType<IReadOnlyList<CourseDetailsResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<CourseDetailsResponse>>> GetMine()
        => Ok(await courseService.GetOwnedAsync(User.GetUserId()));

    /// <summary>Shows course details with the number of active registrations and available spots.</summary>
    /// <remarks>Drafts and cancelled courses are only visible to their owner. Everyone else gets 404.</remarks>
    /// <param name="courseId">The id of the course.</param>
    /// <returns>The course details.</returns>
    /// <response code="200">The course was found.</response>
    /// <response code="404">The course does not exist or is not visible to the caller.</response>
    [HttpGet("{courseId:guid}")]
    [AllowAnonymous]
    [ProducesResponseType<CourseDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseDetailsResponse>> GetById(Guid courseId)
        => Ok(await courseService.GetByIdAsync(courseId, User.TryGetUserId()));

    /// <summary>Creates a course. The logged-in instructor becomes the owner.</summary>
    /// <remarks>If no status is given, the course is created as a Draft.</remarks>
    /// <param name="request">The course data.</param>
    /// <returns>The created course.</returns>
    /// <response code="201">The course was created. The Location header points to the new course.</response>
    /// <response code="400">One or more fields are invalid.</response>
    /// <response code="401">Missing or invalid token.</response>
    /// <response code="403">The user is not an instructor.</response>
    [HttpPost]
    [Authorize(Roles = "Instructor")]
    [ProducesResponseType<CourseDetailsResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CourseDetailsResponse>> Create(CourseRequest request)
    {
        var course = await courseService.CreateAsync(User.GetUserId(), request);
        return CreatedAtAction(nameof(GetById), new { courseId = course.Id }, course);
    }

    /// <summary>Updates a course the logged-in instructor owns.</summary>
    /// <param name="courseId">The id of the course.</param>
    /// <param name="request">The new course data. If status is left out, the current status is kept.</param>
    /// <returns>The updated course.</returns>
    /// <response code="200">The course was updated.</response>
    /// <response code="400">One or more fields are invalid.</response>
    /// <response code="401">Missing or invalid token.</response>
    /// <response code="403">The user is not an instructor, or does not own the course.</response>
    /// <response code="404">The course does not exist.</response>
    /// <response code="409">The new capacity is lower than the number of active registrations.</response>
    [HttpPut("{courseId:guid}")]
    [Authorize(Roles = "Instructor")]
    [ProducesResponseType<CourseDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CourseDetailsResponse>> Update(Guid courseId, CourseRequest request)
        => Ok(await courseService.UpdateAsync(courseId, User.GetUserId(), request));

    /// <summary>Deletes a course the logged-in instructor owns.</summary>
    /// <remarks>Only allowed when the course has no active registrations.</remarks>
    /// <param name="courseId">The id of the course.</param>
    /// <response code="204">The course was deleted.</response>
    /// <response code="401">Missing or invalid token.</response>
    /// <response code="403">The user is not an instructor, or does not own the course.</response>
    /// <response code="404">The course does not exist.</response>
    /// <response code="409">The course has active registrations.</response>
    [HttpDelete("{courseId:guid}")]
    [Authorize(Roles = "Instructor")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid courseId)
    {
        await courseService.DeleteAsync(courseId, User.GetUserId());
        return NoContent();
    }
}
