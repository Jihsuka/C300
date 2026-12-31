using C300.Repos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace C300.Controllers;

public class EnterpriseController : Controller
{
    private readonly EnterpriseRepository _repository;

    public EnterpriseController(EnterpriseRepository repository)
    {
        _repository = repository;
    }

    [Authorize(Roles = "admin, helpdesk")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        return View(await _repository.GetAsync(ct));
    }
}
