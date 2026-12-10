using System.Net;
using System.Net.Http.Json;
using Fillip_kursplassen.Dtos;

namespace Fillip_kursplassen.Tests.Integration;

public class RateLimitTests(KursplassenApiFactory factory) : IClassFixture<KursplassenApiFactory>
{
    [Fact]
    public async Task Sixth_login_attempt_within_a_minute_returns_429_with_retry_after()
    {
        var client = factory.CreateClient();
        var request = new LoginRequest("finnes.ikke@test.no", "FeilPassord1!");

        for (var i = 0; i < 5; i++)
        {
            var attempt = await client.PostAsJsonAsync("/api/auth/login", request);
            Assert.Equal(HttpStatusCode.Unauthorized, attempt.StatusCode);
        }

        var blocked = await client.PostAsJsonAsync("/api/auth/login", request);

        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.True(blocked.Headers.Contains("Retry-After"));
    }
}
