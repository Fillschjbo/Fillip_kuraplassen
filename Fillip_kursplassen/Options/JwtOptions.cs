namespace Fillip_kursplassen.Options;

/// <summary>Typed view of the "Jwt" section in appsettings (Options pattern).</summary>
public class JwtOptions
{
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public int ExpiresMinutes { get; set; } = 60;
}
