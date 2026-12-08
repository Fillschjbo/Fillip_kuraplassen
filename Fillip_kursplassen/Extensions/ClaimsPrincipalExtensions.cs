using System.Security.Claims;
using Fillip_kursplassen.Errors;

namespace Fillip_kursplassen.Extensions;

/// <summary>Reads the user id from the validated JWT (never from the request body).</summary>
public static class ClaimsPrincipalExtensions
{
    public static Guid? TryGetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var id) ? id : null;
    }

    public static Guid GetUserId(this ClaimsPrincipal user)
        => user.TryGetUserId() ?? throw new UnauthorizedException("Missing or invalid user id in token.");
}
