using Microsoft.AspNetCore.Mvc;

namespace C300.Controllers;

public class HealthController : Controller
{
    [HttpGet("/health")]
    public async Task<IActionResult> Health(CancellationToken ct)
    {
        try
        {
            var result = await Db.QueryFirstOrDefaultAsync<int>("SELECT 1", new { }, ct);
            return Ok(new { status = "ok", database = result == 1 ? "up" : "unexpected", timestamp = DateTime.UtcNow });
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { status = "error", error = ex.Message });
        }
    }
}
