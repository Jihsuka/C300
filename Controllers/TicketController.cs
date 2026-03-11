using C300.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RP.SOI.DotNet.Utils;
using System.Data;
using System.Security.Claims;

namespace C300.Controllers;

public class TicketController : Controller
{
    #region About
    [AllowAnonymous]
    public IActionResult About()
    {
        return View();
    }
    #endregion

    #region Home / Index
    [Authorize]
    public IActionResult Index()
    {
        LoadAdhocNotification();

        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        TempData["UserId"] = userId;
        DataTable dt = DBUtl.GetTable("SELECT * FROM Ticket ORDER BY DateTime DESC");
        return View("Index", dt.Rows);
    }
    #endregion

    #region Create ticket view
    [Authorize]
    public IActionResult Create()
    {
        return View();
    }
    #endregion

    #region Create ticket post
    [Authorize]
    [HttpPost]
    public IActionResult Create(TicketModel ticket)
    {
        ModelState.Remove("Condition");
        ModelState.Remove("Solution");
        ModelState.Remove("Submission");
        ModelState.Remove("Assigned");

        if (!ModelState.IsValid)
        {
            foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
            {
                TempData["Message"] += error.ErrorMessage + " ";
            }
            TempData["MsgType"] = "danger";
            return View("Create");
        }

        string userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";

        string assignedHelpdeskId = GetAvailableHelpdesk();

        string insert = @"INSERT INTO Ticket(Title, Reason, Category, Threat, Condition, Submission, DateTime, Assigned) VALUES
                          ('{0}', '{1}', '{2}', '{3}', 'Submit', '{4}', '{5:yyyy-MM-dd HH:mm:ss}', '{6}')";
        int res = DBUtl.ExecSQL(insert, ticket.Title, ticket.Reason, ticket.Category,
                                ticket.Threat, userId, DateTime.Now, assignedHelpdeskId);
        if (res == 1)
        {
            TempData["Message"] = "Ticket Created";
            TempData["MsgType"] = "success";
        }
        else
        {
            TempData["Message"] = DBUtl.DB_Message;
            TempData["MsgType"] = "danger";
        }
        return RedirectToAction("Index");
    }
    #endregion

    #region Update ticket view
    [Authorize(Roles = "admin, helpdesk")]
    public IActionResult Update(string id)
    {
        string sql = @"SELECT PID, Title, Reason, Category, Threat, Condition, Submission, Solution, Assigned FROM Ticket WHERE PID='{0}'";
        List<TicketModel> list = DBUtl.GetList<TicketModel>(sql, id);
        if (list.Count == 1)
        {
            if (list[0].Condition == "Close")
            {
                TempData["Message"] = "Unable to update a closed ticket";
                TempData["MsgType"] = "danger";
                return RedirectToAction("Index");
            }
            return View(list[0]);
        }
        else
        {
            TempData["Message"] = "Ticket not found";
            TempData["MsgType"] = "warning";
            return RedirectToAction("Index");
        }
    }
    #endregion

    #region Update ticket post
    [Authorize(Roles = "admin, helpdesk")]
    [HttpPost]
    public IActionResult Update(TicketModel ticket)
    {
        ModelState.Remove("Submission");

        if (!ModelState.IsValid)
        {
            TempData["Message"] = "Invalid Input";
            TempData["MsgType"] = "warning";
            string fetchSql = @"SELECT PID, Title, Reason, Category, Threat, Condition, Submission, Solution, Assigned FROM Ticket WHERE PID='{0}'";
            List<TicketModel> current = DBUtl.GetList<TicketModel>(fetchSql, ticket.PID.ToString());
            return View(current.Count == 1 ? current[0] : ticket);
        }

        string update = @"UPDATE Ticket SET Title='{1}', Reason='{2}', Category='{3}', 
                          Threat='{4}', Condition='{5}', Submission='{6}', Solution='{7}' WHERE PID={0}";
        int res = DBUtl.ExecSQL(update, ticket.PID, ticket.Title, ticket.Reason,
                                ticket.Category, ticket.Threat, ticket.Condition,
                                ticket.Submission, ticket.Solution);
        if (res == 1)
        {
            TempData["Message"] = "Ticket Updated";
            TempData["MsgType"] = "success";

            if (ticket.Condition == "Close" && !string.IsNullOrEmpty(ticket.Assigned))
            {
                DBUtl.ExecSQL("UPDATE ITuser SET IsAvailable='1' WHERE UserId='{0}'", ticket.Assigned);
            }
        }
        else
        {
            TempData["Message"] = DBUtl.DB_Message;
            TempData["MsgType"] = "danger";
        }
        return RedirectToAction("Index");
    }
    #endregion

    #region Delete ticket
    [Authorize(Roles = "admin, helpdesk")]
    public IActionResult Delete(int id)
    {
        DataTable ds = DBUtl.GetTable("SELECT * FROM Ticket WHERE Pid={0}", id);
        if (ds.Rows.Count != 1)
        {
            TempData["Message"] = "Ticket does not exist";
            TempData["MsgType"] = "warning";
        }
        else
        {
            string assignedTo = ds.Rows[0]["Assigned"]?.ToString() ?? "";
            string condition = ds.Rows[0]["Condition"]?.ToString() ?? "";
            if (!string.IsNullOrEmpty(assignedTo) && condition != "Close")
            {
                DBUtl.ExecSQL("UPDATE ITuser SET IsAvailable='1' WHERE UserId='{0}'", assignedTo);
            }

            int res = DBUtl.ExecSQL("DELETE FROM Ticket WHERE Pid={0}", id);
            if (res == 1)
            {
                TempData["Message"] = "Ticket Deleted";
                TempData["MsgType"] = "success";
            }
            else
            {
                TempData["Message"] = DBUtl.DB_Message;
                TempData["MsgType"] = "danger";
            }
        }
        return RedirectToAction("Index");
    }
    #endregion

    #region View ticket (helpdesk/admin list view)
    [Authorize(Roles = "admin, helpdesk")]
    public IActionResult ViewTicket()
    {
        List<TicketModel> list = DBUtl.GetList<TicketModel>("SELECT * FROM Ticket ORDER BY DateTime DESC");
        return View(list);
    }
    #endregion

    #region Solution view
    [Authorize]
    public IActionResult Solution(int id)
    {
        List<TicketModel> list = DBUtl.GetList<TicketModel>(
            "SELECT PID, Title, Reason, Category, Threat, Condition, Submission, Assigned, Solution FROM Ticket WHERE PID={0}", id);
        return View(list);
    }
    #endregion

    #region Solution Update view
    [Authorize(Roles = "admin, helpdesk")]
    public IActionResult SolutionUpdate(string id)
    {
        string sql = "SELECT * FROM Ticket WHERE PID='{0}'";
        List<TicketModel> list = DBUtl.GetList<TicketModel>(sql, id);
        if (list.Count == 1)
        {
            TempData["pid"] = id;
            return View(list[0]);
        }
        else
        {
            TempData["Message"] = "Solution not found";
            TempData["MsgType"] = "warning";
            return RedirectToAction("Index");
        }
    }
    #endregion

    #region Adhoc notification loader (private helper)
    private void LoadAdhocNotification()
    {
        string sql = "SELECT TOP 1 * FROM Adhoc ORDER BY NotifDate DESC";
        List<AdHocModel> list = DBUtl.GetList<AdHocModel>(sql);
        if (list.Count > 0)
        {
            TempData["Adhoc"] = list[0].Title;
        }
        TempData["MsgType1"] = "warning";
    }
    #endregion

    #region Helpdesk assignment algorithm (private helper)
    private string GetAvailableHelpdesk()
    {
        //Get all available helpdesk staff
        List<UserModel> availableStaff = new();
        foreach (var row in DBUtl.GetList("SELECT * FROM ITuser WHERE UserRole='helpdesk' AND IsAvailable=1"))
        {
            availableStaff.Add(new UserModel { UserId = row.UserId });
        }

        //Get all user IDs currently on approved leave
        HashSet<string> onLeave = new();
        foreach (var leave in DBUtl.GetList("SELECT * FROM Leave"))
        {
            DateTime start = leave.LeaveStartDate;
            DateTime end = leave.LeaveEndDate;
            if (DateTime.Now >= start && DateTime.Now <= end)
            {
                onLeave.Add((string)leave.SubmittedBy);
            }
        }

        //Filter out staff who are on leave
        List<UserModel> agents = availableStaff
            .Where(u => !onLeave.Contains(u.UserId))
            .ToList();

        if (agents.Count > 0)
        {
            Random random = new Random();
            var selected = agents[random.Next(0, agents.Count)];
            //Mark the selected helpdesk as unavailable
            DBUtl.ExecSQL("UPDATE ITuser SET IsAvailable='0' WHERE UserId='{0}'", selected.UserId);
            return selected.UserId;
        }

        //No helpdesk available — ticket will have empty Assigned field
        TempData["Message"] = "No helpdesk staff are currently available. Ticket created unassigned.";
        TempData["MsgType"] = "warning";
        return "";
    }
    #endregion
}
