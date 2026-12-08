using Microsoft.AspNetCore.Mvc;

namespace Fillip_kursplassen.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PingController : ControllerBase
{
    [HttpGet]
    public ActionResult<string> Ping()
    {
        return Ok("pong");
    }
}