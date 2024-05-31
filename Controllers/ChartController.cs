using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace C300.Controllers;

public class ChartController : Controller
{
    #region Status
    [Authorize(Roles = "admin, helpdesk")]
    public IActionResult Status(string interval)
    {
        ViewData["SelectedInterval"] = interval;
        DataCollect(1, interval);
        ViewData["Chart"] = "pie";
        ViewData["Title"] = "Status";
        ViewData["ShowLegend"] = "true";
        return View("Summary");
    }
    #endregion

    #region category
    [Authorize(Roles = "admin, helpdesk")]
    public IActionResult Category(string interval)
    {
        DataCollect(2, interval);
        ViewData["Chart"] = "bar";
        ViewData["Title"] = "Category";
        ViewData["ShowLegend"] = "false";
        return View("Summary");
    }
    #endregion

    #region data collection
    private void DataCollect(int x, string interval)
    {
        int[] status = new int[] { 0, 0, 0, 0, 0 };
        int[] category = new int[] { 0, 0, 0, 0 };
        DateTime end = DateTime.Now;
        DateTime start = end;

        string query = "SELECT * FROM TICKET";

        if (interval == "Monthly")
        {
            start = end.AddDays(-30);
        }
        else if (interval == "Quarterly")
        {
            start = end.AddMonths(-3);
        }
        else if (interval == "Yearly")
        {
            start = end.AddYears(-1);
        }
        else
        {
            query = "SELECT * FROM TICKET";
        }

        List<TicketModel> list = DBUtl.GetList<TicketModel>(query);
        foreach (TicketModel ticket in list)
        {
            if (interval == "Default" || interval == null)
            {
                if ((ticket.Condition == "Submit") || (ticket.Condition == "Open")) status[0]++;
                else if (ticket.Condition == "Pending") status[1]++;
                else if (ticket.Condition == "Resolved") status[2]++;
                else if (ticket.Condition == "Close") status[3]++;
                else status[4]++;
            }

            if (ticket.Category == "Software") category[0]++;
            else if (ticket.Category == "Hardware") category[1]++;
            else if (ticket.Category == "Service request") category[2]++;
            else category[3]++;

            if (interval == "Monthly" || interval == "Quarterly" || interval == "Yearly")
            {
                if (ticket.Condition == "Submit" && ticket.DateTime <= end && ticket.DateTime >= start) status[0]++;
                else if (ticket.Condition == "Pending" && ticket.DateTime <= end && ticket.DateTime >= start) status[1]++;
                else if (ticket.Condition == "Resolved" && ticket.DateTime <= end && ticket.DateTime >= start) status[2]++;
                else if (ticket.Condition == "Close" && ticket.DateTime <= end && ticket.DateTime >= start) status[3]++;
                else status[4]++;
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
                ViewData["Labels"] = new[] { "Software", "Hardware", "Service request", "Others" };
                ViewData["Data"] = category;
            }
          
        }
    }
    #endregion
}