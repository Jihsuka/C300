using C300.Models;
using C300.Repos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RP.SOI.DotNet.Utils;

namespace C300.Controllers;

public class ChartController : Controller
{
    private readonly TicketRepository _tickets;

    public ChartController(TicketRepository tickets)
    {
        _tickets = tickets;
    }

    #region Status chart
    [Authorize(Roles = "admin, helpdesk")]
    public async Task<IActionResult> Status(string interval, CancellationToken ct)
    {
        ViewData["SelectedInterval"] = interval;
        var data = await _tickets.GetStatusDistributionAsync(interval, ct);
        ViewData["Labels"] = data.Select(x => x.Label).ToArray();
        ViewData["Data"] = data.Select(x => x.Value).ToArray();
        ViewData["Colors"] = data.Select(x => x.Color).ToArray();
        ViewData["Legend"] = "Tickets by status";
                ViewData["Chart"] = "bar";
                ViewData["Title"] = "Status";
                ViewData["ShowLegend"] = "false";
                return View("Summary");
    }
    #endregion

    #region Category chart
    [Authorize(Roles = "admin, helpdesk")]
    public async Task<IActionResult> Category(string interval, CancellationToken ct)
        {
            ViewData["SelectedInterval"] = interval;
            var data = await _tickets.GetCategoryDistributionAsync(interval, ct);
        ViewData["Labels"] = data.Select(x => x.Label).ToArray();
        ViewData["Data"] = data.Select(x => x.Value).ToArray();
        ViewData["Colors"] = data.Select(x => x.Color).ToArray();
        ViewData["Legend"] = "Tickets by category";
        ViewData["Chart"] = "bar";
        ViewData["Title"] = "Category";
        ViewData["ShowLegend"] = "false";
        return View("Summary");
    }
    #endregion

    #region Data collection
    private void DataCollect(int x, string interval)
    {
        int[] status = new int[] { 0, 0, 0, 0, 0 };
        int[] category = new int[] { 0, 0, 0, 0 };

        DateTime end = DateTime.Now;
        DateTime start = interval switch
        {
            "Monthly" => end.AddDays(-30),
            "Quarterly" => end.AddMonths(-3),
            "Yearly" => end.AddYears(-1),
            _ => DateTime.MinValue
        };

        List<TicketModel> list = DBUtl.GetList<TicketModel>("SELECT * FROM Ticket");

        foreach (TicketModel ticket in list)
        {

            bool inRange = (interval == "Default" || interval == null)
                           || (ticket.DateTime >= start && ticket.DateTime <= end);

            if (inRange)
            {
                //Status counting
                if (ticket.Condition == "Submit" || ticket.Condition == "Open") status[0]++;
                else if (ticket.Condition == "Pending") status[1]++;
                else if (ticket.Condition == "Resolved") status[2]++;
                else if (ticket.Condition == "Close") status[3]++;
                else status[4]++;

                //Category counting — only count tickets within the time range
                if (ticket.Category == "Software") category[0]++;
                else if (ticket.Category == "Hardware") category[1]++;
                else if (ticket.Category == "Service request") category[2]++;
                else category[3]++;
            }
        }

        if (x == 1)
        {
            ViewData["Legend"] = "Tickets by status";
            ViewData["Colors"] = new[] { "#32CD32", "#00BFFF", "#DC143C", "#FF6F61", "#DA70D6" };
            ViewData["Labels"] = new[] { "Submitted / Open", "Pending", "Resolved", "Closed", "Others" };
            ViewData["Data"] = status;
        }
        else if (x == 2)
        {
            ViewData["Legend"] = "Tickets by category";
            ViewData["Colors"] = new[] { "#32CD32", "#00BFFF", "#DC143C", "#FF6F61" };
            ViewData["Labels"] = new[] { "Software", "Hardware", "Service Request", "Others" };
            ViewData["Data"] = category;
        }
    }
    #endregion
}
