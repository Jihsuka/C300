using C300.Repos;
using Microsoft.AspNetCore.Mvc;

namespace C300.Controllers;

[ApiController]
[Route("api/enterprise")]
public class EnterpriseApiController : ControllerBase
{
    private readonly EnterpriseRepository _repository;
    private readonly IConfiguration _configuration;

    public EnterpriseApiController(EnterpriseRepository repository, IConfiguration configuration)
    {
        _repository = repository;
        _configuration = configuration;
    }

    [HttpGet]
    public async Task<IActionResult> All(CancellationToken ct)
    {
        if (!IsAuthorized()) return Unauthorized();
        return Ok(await _repository.GetAsync(ct));
    }

    private bool IsAuthorized()
    {
        var expected = _configuration["ApiSettings:ApiKey"];
        var provided = Request.Headers["X-Api-Key"].ToString();
        return !string.IsNullOrWhiteSpace(expected) && provided == expected;
    }
}
