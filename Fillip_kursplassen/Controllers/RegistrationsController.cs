using Fillip_kursplassen.Dtos;
using Fillip_kursplassen.Extensions;
using Fillip_kursplassen.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fillip_kursplassen.Controllers;

[ApiController]
[Route("api/registrations")]
[Authorize(Roles = "Participant")]
[Produces("application/json")]
public class RegistrationsController(IRegistrationService registrationService) : ControllerBase
{
    [HttpPost("/api/courses/{courseId:guid}/registrations")]
    [ProducesResponseType<RegistrationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegistrationResponse>> Register(Guid courseId)
    {
        var registration = await registrationService.RegisterAsync(courseId, User.GetUserId());
        return StatusCode(StatusCodes.Status201Created, registration);
    }

    [HttpGet("mine")]
    [ProducesResponseType<IReadOnlyList<RegistrationResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RegistrationResponse>>> GetMine()
        => Ok(await registrationService.GetMineAsync(User.GetUserId()));

    [HttpDelete("{registrationId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(Guid registrationId)
    {
        await registrationService.CancelAsync(registrationId, User.GetUserId());
        return NoContent();
    }
}
