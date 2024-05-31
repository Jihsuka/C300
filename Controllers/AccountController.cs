using C300.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RP.SOI.DotNet.Utils;
using System.Reflection.Metadata.Ecma335;
using System.Data.SqlClient;
using System.Security.Claims;
using System.Net.Sockets;
using System.Collections.Generic;
using System.ComponentModel;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using System;

namespace C300.Controllers;

public class AccountController : Controller
{

    private const string LOGIN_SQL =
       @"SELECT * FROM ITuser 
            WHERE UserId = '{0}' 
              AND UserPw = HASHBYTES('SHA1', '{1}')";

    private const string LASTLOGIN_SQL =
       @"UPDATE ITuser SET LastLogin=GETDATE() WHERE UserID='{0}'";

    private const string ROLE_COL = "UserRole";
    private const string NAME_COL = "UserID";
    private const string EMAIL_COL = "Email";

    private const string REDIRECT_CNTR = "Ticket";
    private const string REDIRECT_ACTN = "Index";

    private const string LOGIN_VIEW = "UserLogin";



    #region Login view
    [AllowAnonymous]
    public IActionResult Login(string returnUrl = null!)
    {
        TempData["ReturnUrl"] = returnUrl;
        return View(LOGIN_VIEW);
    }
    #endregion

    #region Login post
    [AllowAnonymous]
    [HttpPost]
    public IActionResult Login(LoginModel user)
    {
        if (!AuthenticateUser(user.UserID, user.Password, out ClaimsPrincipal principal))
        {
            TempData["Message"] = "Incorrect User ID or Password";
            TempData["MsgType"] = "warning";
            return View(LOGIN_VIEW);
        }
        else
        {

            HttpContext.SignInAsync(
               CookieAuthenticationDefaults.AuthenticationScheme,
               principal,
               new AuthenticationProperties
               {
                   IsPersistent = user.RememberMe

               });


            DBUtl.ExecSQL(LASTLOGIN_SQL, user.UserID);

            if (TempData["returnUrl"] != null)
            {
                string returnUrl = TempData["returnUrl"]!.ToString()!;
                if (Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);
            }

            return RedirectToAction(REDIRECT_ACTN, REDIRECT_CNTR);
        }
    }
    #endregion


    #region logout
    [Authorize]
    public IActionResult Logoff(string returnUrl = null!)
    {
        HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        if (Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return RedirectToAction(REDIRECT_ACTN, REDIRECT_CNTR);
    }
    #endregion


    #region Forbidden
    [AllowAnonymous]
    public IActionResult Forbidden()
    {
        return View();
    }
    #endregion


    #region Display users
    [Authorize(Roles = "admin")]
    public IActionResult Users()
    {
        List<UserModel> list = DBUtl.GetList<UserModel>("SELECT * FROM ITuser WHERE UserRole='user' OR UserRole='Helpdesk'");
        return View(list);
    }
    #endregion

    #region userregister view
    [AllowAnonymous]
    public IActionResult UserRegister()
    {
        return View();
    }
    #endregion

    #region userregister post
    [AllowAnonymous]
    [HttpPost]
    public IActionResult UserRegister(UserModel usr)
    {
        string elist = "";
        string ulist = "";
        ModelState.Remove("UserRole"); //all new register will be user
        List<UserModel> list = DBUtl.GetList<UserModel>("SELECT * FROM ITuser");
        foreach (var getlist in list)
        {
            elist = getlist.Email;
            ulist = getlist.UserId;
        }
        if (usr.Email != elist || usr.UserId != ulist)
        {
            if (!ModelState.IsValid)
            {
                TempData["Message"] = "Invalid Input";
                TempData["MsgType"] = "warning";
                return View("UserRegister");

            }
            else
            {
                string sql =
                  @"INSERT INTO ITUser(UserId, UserPw, Email, MobileNo, UserRole, School)
                VALUES('{0}', HASHBYTES('SHA1','{1}'), '{2}', '{3}', 'user', '{4}')";

                if (DBUtl.ExecSQL(sql, usr.UserId, usr.UserPw, usr.Email, usr.MobileNo, usr.School) == 1)
                {
                    string template = @"<h2> Hi {1}, </h2><br/>
                                <h1 style='color:red;'> Welcome to the system </h1>
                                <h3 style='color:blue;'>  PROJECT ID: SOI-2023-2310-0052  </h3><br/> 
                                Your User ID is <b style='background-color:yellow;'> {1} </b>  and Password is <b style='background-color:yellow;'> {2} </b>.
                                <br><br/>";

                    string title = "Registration Successul - Welcome";
                    string message = String.Format(template, usr.Email, usr.UserId, usr.UserPw);
                    string result;


                    if (EmailUtl.SendEmail(usr.Email, title, message, out result))
                    {

                        TempData["Message"] = "User Successfully Registered";
                        TempData["MsgType"] = "success";
                        return View("UserLogin");

                    }

                    else
                    {
                        TempData["Message"] = result;
                        TempData["MsgType"] = "warning";
                    }
                }
                else
                {
                    TempData["Message"] = "User ID already exist";
                    TempData["MsgType"] = "danger";
                    return View("UserRegister");
                }
            }
            return View("UserLogin");
        }
        else
        {
            TempData["Message"] = "Email or UserID has already registered";
            TempData["MsgType"] = "warning";
        }
        return View("UserRegister");
    }

    #endregion

    #region StaffRegister view
    [Authorize(Roles = "admin")]
    public IActionResult StaffRegister()
    {
        return View("StaffRegister");
    }
    #endregion

    #region StaffRegister post
    [Authorize(Roles = "admin")]
    [HttpPost]
    public IActionResult StaffRegister(AdminModel staffmember)
    {
        ModelState.Remove("UserRole");     // All new users have role set to 'helpdesk'.
        if (!ModelState.IsValid)
        {
            foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
            {
                TempData["Message"] += string.Format(error.ErrorMessage);
            }
            TempData["MsgType"] = "danger";
            return View("StaffRegister");
        }
        else
        {

            string insert = @"INSERT INTO ITuser(UserId, UserPw, Email, MobileNo, School, UserRole) VALUES
                 ('{0}', HASHBYTES('SHA1', '{1}'), '{2}', '{3}', 'nil', 'helpdesk')";

            if (DBUtl.ExecSQL(insert, staffmember.UserId, staffmember.UserPw2, staffmember.Email, staffmember.MobileNo) == 1)
            {
                string template = "Staff {0}, \n\r" +
                                  "Has been registered! \n\r";
                string title = "Registration Successful - Welcome";
                string message = String.Format(template, staffmember.UserId);

                bool outcome = !string.IsNullOrEmpty(title);
                string result = "Something went wrong.";
                if (outcome)
                {
                    TempData["Message"] = "Staff Successfully Registered";
                    TempData["MsgType"] = "success";
                }
                else
                {
                    TempData["Message"] = result;
                    TempData["MsgType"] = "warning";
                }
            }
            else
            {
                TempData["Message"] = DBUtl.DB_Message;
                TempData["MsgType"] = "danger";
            }
            return RedirectToAction(REDIRECT_ACTN, REDIRECT_CNTR);
        }
    }
    #endregion

    #region Delete user
    [Authorize(Roles = "admin, Helpdesk")]
    public IActionResult Delete(string id)
    {
        string delete = "DELETE FROM ITuser WHERE UserId='{0}'";
        int res = DBUtl.ExecSQL(delete, id);
        if (res == 1)
        {
            TempData["Message"] = "User Record Deleted";
            TempData["MsgType"] = "success";
        }
        else
        {
            TempData["Message"] = DBUtl.DB_Message;
            TempData["MsgType"] = "danger";
        }

        return RedirectToAction("Users");
    }
    #endregion


    #region send request link
    public ActionResult SendRequestLink()
    {
        return View();
    }
    #endregion

    #region send request link post
    [HttpPost]
    public ActionResult SendRequestLink(UserModel model)
    {
        try
        {
            // Check if the email exists in the database
            bool emailExists = false;
            foreach (var row in DBUtl.GetList("SELECT * FROM ITuser"))
            {
                if (row.Email == model.Email)
                {
                    emailExists = true;
                    break;
                }
            }

            if (!emailExists)
            {
                TempData["Message"] = "Email not found in the database.";
                TempData["MsgType"] = "warning";
                return RedirectToAction("Login");
            }

            // Send reset link email
            string template = @"<h2> Dear User, </h2><br/>
                            <h1 style='color:red;'> Here is your password reset link </h1>
                            <br/> 
                            <a href='http://localhost:19011/Account/ResetPassword'>Reset Password Link</a>
                            <br><br/>";
            string title = "Password Reset Request";
            string message = String.Format(template);
            string result;

            if (EmailUtl.SendEmail(model.Email, title, message, out result))
            {
                TempData["Message"] = "Check your email, the password reset link has been sent successfully.";
                TempData["MsgType"] = "success";
                return RedirectToAction("Login");
            }
            else
            {
                TempData["Message"] = result;
                TempData["MsgType"] = "warning";
                return RedirectToAction("Login");
            }
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", "An error occurred: " + ex.Message);
            return View(model);
        }

    }
    #endregion



    #region ResetPassword view
    public ActionResult ResetPassword()
    {
        return View();
    }
    #endregion


    #region Reesetpassword post
    [HttpPost]
    public ActionResult ResetPassword(UserModel model)
    {
        try
        {
            // Validate user credentials, retrieve user record from the database
            int id = 0;
            string update = @"UPDATE ITuser SET UserPw = HASHBYTES('SHA1','{0}') WHERE Email = '{1}' ";
            int res = DBUtl.ExecSQL(update, model.UserPw, model.Email);
            foreach (var row in DBUtl.GetList("SELECT * FROM ITuser"))
            {
                if (row.Email == model.Email)
                {
                    id = int.Parse(row.UserId);
                }
            }


            if (res == 1)
            {
                string template = @"<h2> Dear {1}, </h2><br/>
                                <h1 style='color:red;'> You Have Resetted Your Password </h1>
                                <br/> 
                                Your New password is <b style='background-color:yellow;'> {2} </b></b>.
                                <br><br/>";
                string title = "Password Reset Successfully";
                string message = String.Format(template, model.Email, id, model.UserPw);
                string result;

                if (EmailUtl.SendEmail(model.Email, title, message, out result))
                {

                    TempData["Message"] = "Password Reset Successfully";
                    TempData["MsgType"] = "success";
                    return View("UserLogin");

                }


                else
                {
                    TempData["Message"] = result;
                    TempData["MsgType"] = "warning";
                }
            }
            else
            {
                TempData["Message"] = DBUtl.DB_Message;
                TempData["MsgType"] = "danger";
            }
            return RedirectToAction("ResetPassword");
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", "An error occurred: " + ex.Message);
            return View(model);
        }

    }
    #endregion


    #region verification
    [AllowAnonymous]
    public IActionResult VerifyUserID(string userId)
    {
        string select = $"SELECT * FROM ITuser WHERE Userid='{userId}'";
        if (DBUtl.GetTable(select).Rows.Count > 0)
        {
            return Json($"[{userId}] already in use");
        }
        return Json(true);
    }
    #endregion


    #region authentication
    private static bool AuthenticateUser(string uid, string pw, out ClaimsPrincipal principal)
    {
        principal = null!;

        System.Data.DataTable ds = DBUtl.GetTable(LOGIN_SQL, uid, pw);
        if (ds.Rows.Count == 1)
        {
            principal =
               new ClaimsPrincipal(
                  new ClaimsIdentity(
                     new Claim[] {
                     new Claim(ClaimTypes.NameIdentifier, uid),
                     new Claim(ClaimTypes.Name, ds.Rows[0][NAME_COL].ToString()!),
                     new Claim(ClaimTypes.Role, ds.Rows[0][ROLE_COL].ToString()!)
                     }, "Basic"
                  )
               );
            return true;
        }
        return false;
    }
    #endregion

    #region taking leave view
    [Authorize]
    public IActionResult LOA()
    {
        return View("LOA");
    }
    #endregion

    #region taking leave post
    [Authorize]
    [HttpPost]
    public IActionResult LOA(LeaveModel user)
    {
        if (!ModelState.IsValid)
        {
            foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
            {
                TempData["Message"] += string.Format(error.ErrorMessage);
            }
            TempData["MsgType"] = "danger";
            return View("LOA");
        }
        else if (user.LeaveEndDate < user.LeaveStartDate) 
        {
            TempData["Message"] = "End Date should not be earlier than Start Date";
            TempData["MsgType"] = "danger";
            return View("LOA");
        }
        else if (user.LeaveStartDate > DateTime.Now)
        {
            TempData["Message"] = "Start Date cannot be earlier than today";
            TempData["MsgType"] = "danger";
            return View("LOA");
        }
        else
        {

            string insert = @"INSERT INTO Leave(LeaveStartDate, LeaveEndDate, Reason, SubmittedBy) VALUES
                              ('{0:yyyy-MM-dd}', '{1:yyyy-MM-dd}', '{2}', '{3}')"
            ;
            int res = DBUtl.ExecSQL(insert, user.LeaveStartDate, user.LeaveEndDate, user.Reason, user.StaffId);
            if (res == 1)
            {
                TempData["Message"] = "Leave has been applied";
                TempData["MsgType"] = "success";
            }
            else
            {
                TempData["Message"] = DBUtl.DB_Message;
                TempData["MsgType"] = "danger";
            }
            return RedirectToAction("ViewLeave", "Account");
        }
    }
    #endregion

    #region Display all leave
    [Authorize(Roles = "admin, helpdesk")]
    public IActionResult ViewLeave()
    {
        DataTable dt = DBUtl.GetTable("SELECT * FROM Leave");
        return View("ViewLeave", dt.Rows);
    }
    #endregion

    #region Update leave
    [Authorize(Roles = "admin, helpdesk")]
    public IActionResult UpdateLOA(string id)
    {
        string sql = @"SELECT LeaveID, LeaveStartDate, LeaveEndDate, Reason, SubmittedBy FROM Leave WHERE LeaveID = '{0}'";
        List<LeaveModel> list = DBUtl.GetList<LeaveModel>(sql, id);
        if (list.Count == 1)
        {
            return View(list[0]);
        }
        else
        {
            TempData["Message"] = "Leave not found";
            TempData["MsgType"] = "warning";
            return View("UpdateLOA");
        }
    }

    [Authorize(Roles = "admin, helpdesk")]
    [HttpPost]
    public IActionResult UpdateLOA(LeaveModel user)
    {
        ModelState.Remove("StaffId");
        if (!ModelState.IsValid)
        {
            TempData["Message"] = "Invalid Input";
            TempData["MsgType"] = "warning";
            return View("UpdateLOA");
        }
        else
        {

            string update = @"UPDATE Leave SET LeaveStartDate='{1:yyyy-MM-dd}', LeaveEndDate='{2:yyyy-MM-dd}', Reason='{3}' WHERE LeaveID={0}";
            int res = DBUtl.ExecSQL(update,user.LeaveID, user.LeaveStartDate, user.LeaveEndDate, user.Reason);
            if (res == 1)
            {
                TempData["Message"] = "Leave has been Updated";
                TempData["MsgType"] = "success";
            }
            else
            {
                TempData["Message"] = DBUtl.DB_Message;
                TempData["MsgType"] = "danger";
            }
            return RedirectToAction("ViewLeave", "Account");
        }
    }

    #endregion

    #region delete leave post
    [Authorize(Roles = "admin")]
    public IActionResult DeleteLOA(int id)
    {
        string select = @"SELECT * FROM Leave WHERE LeaveID={0}";
        DataTable ds = DBUtl.GetTable(select, id);
        if (ds.Rows.Count != 1)
        {
            TempData["Message"] = "Leave does not exist";
            TempData["MsgType"] = "warning";
        }
        else
        {
            string delete = "DELETE FROM Leave WHERE LeaveID={0}";
            int res = DBUtl.ExecSQL(delete, id);
            if (res == 1)
            {
                TempData["Message"] = "Leave Deleted";
                TempData["MsgType"] = "success";
            }
            else
            {
                TempData["Message"] = DBUtl.DB_Message;
                TempData["MsgType"] = "danger";
            }

        }
        return RedirectToAction("ViewLeave", "Account");
    }


    #endregion


    #region adhoc create
    public IActionResult CreateNotif()
    {
        return View();
    }
    #endregion

    #region adhoc create post
    [HttpPost]
    public IActionResult CreateNotif(AdHocModel adhoc)
    {

        if (!ModelState.IsValid)
        {
            TempData["Message"] = "Invalid Input";
            TempData["MsgType"] = "warning";
            return RedirectToAction(REDIRECT_ACTN, REDIRECT_CNTR);
        }
        else if (adhoc.NotifDate < DateTime.Today) 
        {
            TempData["Message"] = "Please Enter a date that is today or later";
            TempData["MsgType"] = "warning";
            return RedirectToAction(REDIRECT_ACTN, REDIRECT_CNTR);
        }
        else
        {
            string insert = @"INSERT INTO Adhoc(Title, NotifDate, NotifDesc) VALUES
                              ('{0}', '{1:yyyy-MM-dd HH:mm:ss}', '{2}')"
            ;


            int res = DBUtl.ExecSQL(insert, adhoc.Title, DateTime.Now, adhoc.NotifDesc);
            if (res == 1)
            {
                TempData["Message"] = "Adhoc Created";
                TempData["MsgType"] = "success";
            }
            else
            {
                TempData["Message"] = DBUtl.DB_Message;
                TempData["MsgType"] = "danger";
            }
            return RedirectToAction(REDIRECT_ACTN, REDIRECT_CNTR);
        }
    }
    #endregion

}