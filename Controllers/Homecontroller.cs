using Microsoft.AspNetCore.Mvc;

namespace C300.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("TicketIndex", "Ticket");

        return RedirectToAction("Login", "Account");
    }
}
