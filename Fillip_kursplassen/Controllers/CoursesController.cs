using Fillip_kursplassen.Dtos;
using Fillip_kursplassen.Extensions;
using Fillip_kursplassen.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fillip_kursplassen.Controllers;

[ApiController]
[Route("api/courses")]
[Produces("application/json")]
public class CoursesController(ICourseService courseService) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyList<CourseSummaryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CourseSummaryResponse>>> GetAll()
        => Ok(await courseService.GetPublishedUpcomingAsync());

    [HttpGet("mine")]
    [Authorize(Roles = "Instructor")]
    [ProducesResponseType<IReadOnlyList<CourseDetailsResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CourseDetailsResponse>>> GetMine()
        => Ok(await courseService.GetOwnedAsync(User.GetUserId()));

    [HttpGet("{courseId:guid}")]
    [AllowAnonymous]
    [ProducesResponseType<CourseDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseDetailsResponse>> GetById(Guid courseId)
        => Ok(await courseService.GetByIdAsync(courseId, User.TryGetUserId()));

    [HttpPost]
    [Authorize(Roles = "Instructor")]
    [ProducesResponseType<CourseDetailsResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CourseDetailsResponse>> Create(CourseRequest request)
    {
        var course = await courseService.CreateAsync(User.GetUserId(), request);
        return CreatedAtAction(nameof(GetById), new { courseId = course.Id }, course);
    }

    [HttpPut("{courseId:guid}")]
    [Authorize(Roles = "Instructor")]
    [ProducesResponseType<CourseDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CourseDetailsResponse>> Update(Guid courseId, CourseRequest request)
        => Ok(await courseService.UpdateAsync(courseId, User.GetUserId(), request));

    [HttpDelete("{courseId:guid}")]
    [Authorize(Roles = "Instructor")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid courseId)
    {
        await courseService.DeleteAsync(courseId, User.GetUserId());
        return NoContent();
    }
}
