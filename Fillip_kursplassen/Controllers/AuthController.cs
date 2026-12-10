using Fillip_kursplassen.Dtos;
using Fillip_kursplassen.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Fillip_kursplassen.Controllers;

/// <summary>
/// Registration and login. Both endpoints are anonymous and share the "auth" rate limit
/// of 5 requests per minute per IP address.
/// </summary>
[ApiController]
[Route("api/auth")]
[EnableRateLimiting("auth")]
[Produces("application/json")]
public class AuthController(IAuthService authService) : ControllerBase
{
    /// <summary>Creates a participant account.</summary>
    /// <remarks>The role is always set to Participant by the system and is never read from the request.</remarks>
    /// <param name="request">Email, password and display name for the new account.</param>
    /// <returns>A JWT for the new user.</returns>
    /// <response code="201">The account was created.</response>
    /// <response code="400">One or more fields are invalid.</response>
    /// <response code="409">The email is already registered.</response>
    /// <response code="429">Too many attempts. Try again after the Retry-After header.</response>
    [HttpPost("register")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        var result = await authService.RegisterAsync(request);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    /// <summary>Validates email and password and returns a JWT.</summary>
    /// <param name="request">The user's email and password.</param>
    /// <returns>A JWT with the user id, email and role.</returns>
    /// <response code="200">Login succeeded.</response>
    /// <response code="400">One or more fields are invalid.</response>
    /// <response code="401">Wrong email or password. The same message is used for both.</response>
    /// <response code="429">Too many attempts. Try again after the Retry-After header.</response>
    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
        => Ok(await authService.LoginAsync(request));
}
