using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupportDesk.Application.Abstractions;

namespace SupportDesk.Api.Controllers;

[ApiController]
[Route("api/health")]
[AllowAnonymous]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { status = "ok", time = DateTime.UtcNow });

    /// <summary>Checks that Ollama is running and the custom model is installed.</summary>
    [HttpGet("ai")]
    public async Task<ActionResult<AiHealth>> Ai([FromServices] IAiChatClient ai, CancellationToken ct)
    {
        var health = await ai.CheckHealthAsync(ct);
        return health.ServerReachable && health.ModelAvailable
            ? Ok(health)
            : StatusCode(StatusCodes.Status503ServiceUnavailable, health);
    }
}
