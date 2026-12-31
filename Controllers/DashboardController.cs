using C300.Models;
using C300.Repos;
using C300.Submissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace C300.Controllers;

[Route("Dashboard")]
[Authorize]
public class DashboardController : Controller
{
    private readonly DashboardRepository _repo;

    public DashboardController(DashboardRepository repo)
    {
        _repo = repo;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        if (User.IsInRole(nameof(AppRole.Admin)))
        {
            var stats = await _repo.GetStatsAsync(ct);
            return View("AdminDashboard", stats);
        }
        else if (User.IsInRole(nameof(AppRole.Helpdesk)))
        {
            var data = await _repo.GetHelpdeskStatsAsync(
                User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "", ct);
            return View("HelpdeskDashboard", data);
        }
        else
        {
            var data = await _repo.GetUserStatsAsync(
                User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "", ct);
            return View("UserDashboard", data);
        }
    }
}
