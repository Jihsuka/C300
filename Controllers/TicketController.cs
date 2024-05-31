using C300.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Data;
using System.Net.Sockets;
using RP.SOI.DotNet.Utils;
using System;
using System.Collections;
using System.Security.Claims;
using System.Reflection;

namespace C300.Controllers;
public class TicketController : Controller
{
    #region
    [AllowAnonymous]
    public IActionResult About()
    {
        return View();
    }
    #endregion

    #region home page

    [Authorize]
    public IActionResult Index()
    {
        Adhoc();
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value; //grab the userID
        TempData["UserId"] = userId; // set the user id
        DataTable dt = DBUtl.GetTable("SELECT * FROM Ticket");
        return View("Index", dt.Rows);
    }
    #endregion

    #region create view
    public IActionResult Create()
    {
        return View();

    }
    #endregion

    #region create post
    [HttpPost]
    public IActionResult Create(TicketModel ticket)
    {
        ModelState.Remove("Condition");
        ModelState.Remove("Solution");
        if (!ModelState.IsValid)
        {
            foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
            {
                TempData["Message"] += string.Format(error.ErrorMessage);
            }
            TempData["MsgType"] = "danger";
            return View("Create");
        }
        else
        {
            Helpdesklist(); // make helpdesklist() to run the randomiser
            string insert = @"INSERT INTO Ticket(Title, Reason, Category, Threat, Condition, Submission, DateTime, Assigned) VALUES
                              ('{0}', '{1}', '{2}', '{3}', 'Submit', '{5}', '{6:yyyy-MM-dd HH:mm:ss}', '{7}')";


            int res = DBUtl.ExecSQL(insert, ticket.Title, ticket.Reason, ticket.Category,
                                    ticket.Threat, ticket.Condition, ticket.Submission, DateTime.Now, ViewData["Helpdeskid"]);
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
    }
    #endregion


    #region update ticket view
    [Authorize(Roles = "admin, helpdesk")]
    public IActionResult Update(string id)
    {
        string sql = @"SELECT PID, Title, Reason, Category, Threat, Condition, Submission, Solution, Assigned FROM Ticket WHERE PID ='{0}' ";
        List<TicketModel> list = DBUtl.GetList<TicketModel>(sql, id);
        if (list.Count == 1)
        {
            if (list[0].Condition == "Close") //if condition is close, it will redirect back to index causing it to not be able to update
            {
                TempData["Message"] = "Unable to update ticket due to the condition being Close";
                TempData["MsgType"] = "danger";
                return RedirectToAction("Index");
            }
            else
            {
                return View(list[0]);
            }
        }
        else
        {
            TempData["Message"] = "Ticket not found";
            TempData["MsgType"] = "warning";
            return View("Index");
        }
    }
    #endregion


    #region update ticket post
    [Authorize(Roles = "admin, helpdesk")]
    [HttpPost]
    public IActionResult Update(TicketModel ticket)
    {
        if (!ModelState.IsValid)
        {
            TempData["Message"] = "Invalid Input";
            TempData["MsgType"] = "warning";
            return View("Update");
        }
        else
        {
            string update = @"UPDATE Ticket SET Title='{1}', Reason='{2}', Category='{3}', 
                              Threat='{4}', Condition='{5}', Submission='{6}', Solution='{7}' WHERE PID={0} ";
            int res = DBUtl.ExecSQL(update, ticket.PID, ticket.Title, ticket.Reason,
                                    ticket.Category, ticket.Threat, ticket.Condition, ticket.Submission, ticket.Solution);
            if (res == 1)
            {
                TempData["Message"] = "Ticket Updated";
                TempData["MsgType"] = "success";
                


                if (ticket.Condition == "Close")
                {
                    string ava = "UPDATE ITuser SET IsAvailable = '{0}' WHERE UserId = '{1}'";
                    DBUtl.ExecSQL(ava, true, ticket.Assigned);
                }
            }
            else
            {
                TempData["Message"] = DBUtl.DB_Message;
                TempData["MsgType"] = "danger";
            }
            return RedirectToAction("Index");
        }
    }
    #endregion


    #region delete
    [Authorize(Roles = "admin, helpdesk")]
    public IActionResult Delete(int id)
    {
        string select = @"SELECT * FROM Ticket WHERE Pid={0}";
        DataTable ds = DBUtl.GetTable(select, id);
        if (ds.Rows.Count != 1)
        {
            TempData["Message"] = "Ticket does not exist";
            TempData["MsgType"] = "warning";
        }
        else
        {
            string delete = "DELETE FROM Ticket WHERE Pid={0}";
            int res = DBUtl.ExecSQL(delete, id);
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

    #region get ticket
    [Authorize(Roles = "admin, Helpdesk")]
    public IActionResult ViewTicket()
    {
        List<TicketModel> list = DBUtl.GetList<TicketModel>(
            @"Select * FROM Ticket");
        return View(list);
    }
    #endregion

    #region adhoc
    public IActionResult Adhoc()
    {
        string output = "";
        string sql = @"SELECT * FROM Adhoc";
        List<AdHocModel> list = DBUtl.GetList<AdHocModel>(sql);
        foreach (var getlist in list)
        {
            output = getlist.Title;
        }
        TempData["Adhoc"] = output;
        TempData["MsgType1"] = "warning";
        return View();
    }
    #endregion

    #region solution
    public IActionResult Solution(int id)
    {
        List<TicketModel> list = DBUtl.GetList<TicketModel>(
        @"Select PID, Title, Reason, Category, Threat, Condition, Submission, Assigned, Solution FROM TICKET WHERE PID = " + id + " ");
        return View(list);
    }
    #endregion

    #region Update solution view
    public IActionResult SolutionUpdate(string id)
    {
        string sql = @"SELECT * FROM Ticket WHERE PID ='{0}' ";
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
            return View("Solution");
        }
    }
    #endregion

    #region algorithm
    public ActionResult Helpdesklist()
    {
        int i = 0;
        List<UserModel> lists = new List<UserModel>();
        List<UserModel> Ids = new List<UserModel>();
        List<UserModel> agents = new List<UserModel>();
        foreach (var row in DBUtl.GetList("SELECT * FROM ITuser"))
        {
            if (row.UserRole == "helpdesk" && row.IsAvailable.Equals(true))
            {
                lists.Add(new UserModel { UserId = row.UserId });
            }

        }

        foreach (var leave in DBUtl.GetList("SELECT * FROM Leave"))
        {
            if (DateTime.Now >= leave.LeaveStartDate && DateTime.Now <= leave.LeaveEndDate) //If the leave does not have start date greater than the current date and end date does not less than today date 
            {
                Ids.Add(new UserModel { UserId = leave.SubmittedBy });
            }
        }

        foreach (var user1 in lists) // compare the rresult from lists and Ids. If both userid match mean helpdesk is unavailable, else it is free
        {
            foreach (var user2 in Ids)
            {
                if (user1.UserId != user2.UserId)
                {
                    agents.Add(new UserModel { UserId = user1.UserId });

                }
            }
        }

        if (agents.Count > 0)
        {
            Random random = new Random();
            int index = random.Next(0, agents.Count);
            var selectedAgent = agents[index]; //grab the selected helpdesk staff
            ViewData["Helpdeskid"] = selectedAgent.UserId;
            string update = "UPDATE ITuser SET IsAvailable = '{0}' WHERE UserId = '{1}'";
            DBUtl.ExecSQL(update, false, ViewData["Helpdeskid"]);
        }
        else
        {
            TempData["Message"] = "Helpdesk Staff are unavailable";
            TempData["MsgType"] = "danger";
        }

        return View();
    }


    #endregion
}