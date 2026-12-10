using Fillip_kursplassen.Dtos;
using Fillip_kursplassen.Extensions;
using Fillip_kursplassen.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fillip_kursplassen.Controllers;

/// <summary>
/// Course registrations for participants. A participant can only see and cancel
/// their own registrations (RegistrationOwner).
/// </summary>
[ApiController]
[Route("api/registrations")]
[Authorize(Roles = "Participant")]
[Produces("application/json")]
public class RegistrationsController(IRegistrationService registrationService) : ControllerBase
{
    /// <summary>Registers the logged-in participant for a course.</summary>
    /// <remarks>
    /// The course must be published, not started and have a free spot. The course row is locked
    /// during the registration, so simultaneous requests can never overbook it.
    /// </remarks>
    /// <param name="courseId">The id of the course.</param>
    /// <returns>The new registration with course information.</returns>
    /// <response code="201">The participant is registered.</response>
    /// <response code="401">Missing or invalid token.</response>
    /// <response code="403">The user is not a participant.</response>
    /// <response code="404">The course does not exist or is a draft.</response>
    /// <response code="409">The course is full, has started or is cancelled, or the participant is already registered.</response>
    [HttpPost("/api/courses/{courseId:guid}/registrations")]
    [ProducesResponseType<RegistrationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegistrationResponse>> Register(Guid courseId)
    {
        var registration = await registrationService.RegisterAsync(courseId, User.GetUserId());
        return StatusCode(StatusCodes.Status201Created, registration);
    }

    /// <summary>Lists the logged-in participant's own registrations, active and cancelled.</summary>
    /// <returns>The registrations with course information, ordered by course start time.</returns>
    /// <response code="200">The participant's registrations.</response>
    /// <response code="401">Missing or invalid token.</response>
    /// <response code="403">The user is not a participant.</response>
    [HttpGet("mine")]
    [ProducesResponseType<IReadOnlyList<RegistrationResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<RegistrationResponse>>> GetMine()
        => Ok(await registrationService.GetMineAsync(User.GetUserId()));

    /// <summary>Cancels the logged-in participant's own registration and frees the spot.</summary>
    /// <param name="registrationId">The id of the registration.</param>
    /// <response code="204">The registration was cancelled.</response>
    /// <response code="401">Missing or invalid token.</response>
    /// <response code="403">The registration belongs to another participant.</response>
    /// <response code="404">The registration does not exist.</response>
    /// <response code="409">The registration is already cancelled.</response>
    [HttpDelete("{registrationId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(Guid registrationId)
    {
        await registrationService.CancelAsync(registrationId, User.GetUserId());
        return NoContent();
    }
}
