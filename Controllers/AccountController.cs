using C300.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RP.SOI.DotNet.Utils;
using System.Data;
using System.Security.Claims;

namespace C300.Controllers;

public class AccountController : Controller
{

    private const string LOGIN_SQL =
       @"SELECT * FROM ITuser 
            WHERE UserId = '{0}' 
              AND UserPw = HASHBYTES('SHA1', '{1}')";

    private const string LASTLOGIN_SQL =
       @"UPDATE ITuser SET LastLogin=GETDATE() WHERE UserId='{0}'";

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

            if (TempData["ReturnUrl"] != null)
            {
                string returnUrl = TempData["ReturnUrl"]!.ToString()!;
                if (Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);
            }
            return RedirectToAction(REDIRECT_ACTN, REDIRECT_CNTR);
        }
    }
    #endregion

    #region Logout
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
        List<UserModel> list = DBUtl.GetList<UserModel>(
            "SELECT * FROM ITuser WHERE UserRole='user' OR UserRole='helpdesk'");
        return View(list);
    }
    #endregion

    #region User Register view
    [AllowAnonymous]
    public IActionResult UserRegister()
    {
        return View();
    }
    #endregion

    #region User Register post
    [AllowAnonymous]
    [HttpPost]
    public IActionResult UserRegister(UserModel usr)
    {
        ModelState.Remove("UserRole");
        ModelState.Remove("UserPw2");

        if (!ModelState.IsValid)
        {
            TempData["Message"] = "Invalid Input";
            TempData["MsgType"] = "warning";
            return View("UserRegister");
        }


        DataTable existing = DBUtl.GetTable(
            "SELECT * FROM ITuser WHERE UserId='{0}' OR Email='{1}'",
            usr.UserId, usr.Email);

        if (existing.Rows.Count > 0)
        {
            TempData["Message"] = "User ID or Email is already registered";
            TempData["MsgType"] = "warning";
            return View("UserRegister");
        }

        string sql =
          @"INSERT INTO ITUser(UserId, UserPw, Email, MobileNo, UserRole, School)
            VALUES('{0}', HASHBYTES('SHA1','{1}'), '{2}', '{3}', 'user', '{4}')";

        if (DBUtl.ExecSQL(sql, usr.UserId, usr.UserPw, usr.Email, usr.MobileNo, usr.School) == 1)
        {
            string template = @"<h2>Hi {0},</h2><br/>
                <h1 style='color:red;'>Welcome to the system</h1>
                <h3 style='color:blue;'>PROJECT ID: SOI-2023-2310-0052</h3><br/>
                Your User ID is <b style='background-color:yellow;'>{0}</b> and Password is <b style='background-color:yellow;'>{1}</b>.";
            string title = "Registration Successful - Welcome";
            string message = String.Format(template, usr.UserId, usr.UserPw);
            string result;
            if (EmailUtl.SendEmail(usr.Email, title, message, out result))
            {
                TempData["Message"] = "User Successfully Registered";
                TempData["MsgType"] = "success";
            }
            else
            {
                TempData["Message"] = "Registered, but welcome email could not be sent: " + result;
                TempData["MsgType"] = "warning";
            }
            return View("UserLogin");
        }
        else
        {
            TempData["Message"] = DBUtl.DB_Message;
            TempData["MsgType"] = "danger";
            return View("UserRegister");
        }
    }
    #endregion

    #region Staff Register view
    [Authorize(Roles = "admin")]
    public IActionResult StaffRegister()
    {
        return View("StaffRegister");
    }
    #endregion

    #region Staff Register post
    [Authorize(Roles = "admin")]
    [HttpPost]
    public IActionResult StaffRegister(AdminModel staffmember)
    {
        ModelState.Remove("UserRole");

        if (!ModelState.IsValid)
        {
            foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
            {
                TempData["Message"] += error.ErrorMessage + " ";
            }
            TempData["MsgType"] = "danger";
            return View("StaffRegister");
        }
        string insert = @"INSERT INTO ITuser(UserId, UserPw, Email, MobileNo, School, UserRole) VALUES
             ('{0}', HASHBYTES('SHA1', '{1}'), '{2}', '{3}', 'nil', 'helpdesk')";

        if (DBUtl.ExecSQL(insert, staffmember.UserId, staffmember.UserPw, staffmember.Email, staffmember.MobileNo) == 1)
        {
            TempData["Message"] = "Staff Successfully Registered";
            TempData["MsgType"] = "success";
        }
        else
        {
            TempData["Message"] = DBUtl.DB_Message;
            TempData["MsgType"] = "danger";
        }
        return RedirectToAction(REDIRECT_ACTN, REDIRECT_CNTR);
    }
    #endregion

    #region Delete user
    [Authorize(Roles = "admin")]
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

    #region Send Reset Link view
    [AllowAnonymous]
    public ActionResult SendRequestLink()
    {
        return View();
    }
    #endregion

    #region Send Reset Link post
    [AllowAnonymous]
    [HttpPost]
    public ActionResult SendRequestLink(UserModel model)
    {
        ModelState.Remove("UserId");
        ModelState.Remove("UserPw");
        ModelState.Remove("UserPw2");
        ModelState.Remove("MobileNo");
        ModelState.Remove("UserRole");
        ModelState.Remove("School");

        if (!ModelState.IsValid)
        {
            TempData["Message"] = "Please enter a valid email.";
            TempData["MsgType"] = "warning";
            return View(model);
        }

        DataTable dt = DBUtl.GetTable("SELECT * FROM ITuser WHERE Email='{0}'", model.Email);
        if (dt.Rows.Count == 0)
        {
            TempData["Message"] = "Email not found in the database.";
            TempData["MsgType"] = "warning";
            return View(model);
        }

        string template = @"<h2>Dear User,</h2><br/>
                        <h1 style='color:red;'>Here is your password reset link</h1><br/>
                        <a href='http://localhost:19011/Account/ResetPassword'>Reset Password Link</a><br/>";
        string title = "Password Reset Request";
        string message = template;
        string result;
        if (EmailUtl.SendEmail(model.Email, title, message, out result))
        {
            TempData["Message"] = "Password reset link sent. Check your email.";
            TempData["MsgType"] = "success";
        }
        else
        {
            TempData["Message"] = result;
            TempData["MsgType"] = "warning";
        }
        return RedirectToAction("Login");
    }
    #endregion

    #region Reset Password view
    [AllowAnonymous]
    public ActionResult ResetPassword()
    {
        return View();
    }
    #endregion

    #region Reset Password post
    [AllowAnonymous]
    [HttpPost]
    public ActionResult ResetPassword(UserModel model)
    {
        ModelState.Remove("UserId");
        ModelState.Remove("UserRole");
        ModelState.Remove("MobileNo");
        ModelState.Remove("School");

        if (!ModelState.IsValid)
        {
            TempData["Message"] = "Invalid input.";
            TempData["MsgType"] = "warning";
            return View(model);
        }

        DataTable dt = DBUtl.GetTable("SELECT * FROM ITuser WHERE Email='{0}'", model.Email);
        if (dt.Rows.Count == 0)
        {
            TempData["Message"] = "Email not found.";
            TempData["MsgType"] = "danger";
            return View(model);
        }

        string userId = dt.Rows[0]["UserId"].ToString()!;
        string update = @"UPDATE ITuser SET UserPw = HASHBYTES('SHA1','{0}') WHERE Email = '{1}'";
        int res = DBUtl.ExecSQL(update, model.UserPw, model.Email);

        if (res == 1)
        {
            string template = @"<h2>Dear {0},</h2><br/>
                            <h1 style='color:red;'>Your Password Has Been Reset</h1><br/>
                            Your new password is <b style='background-color:yellow;'>{1}</b>.";
            string title = "Password Reset Successfully";
            string message = String.Format(template, userId, model.UserPw);
            string result;
            if (EmailUtl.SendEmail(model.Email, title, message, out result))
            {
                TempData["Message"] = "Password Reset Successfully";
                TempData["MsgType"] = "success";
            }
            else
            {
                TempData["Message"] = "Password reset but email notification failed: " + result;
                TempData["MsgType"] = "warning";
            }
            return View("UserLogin");
        }
        else
        {
            TempData["Message"] = DBUtl.DB_Message;
            TempData["MsgType"] = "danger";
        }
        return RedirectToAction("ResetPassword");
    }
    #endregion

    #region Verify User ID (Remote Validation)
    [AllowAnonymous]
    public IActionResult VerifyUserID(string userId)
    {
        string select = "SELECT * FROM ITuser WHERE UserId='{0}'";
        if (DBUtl.GetTable(select, userId).Rows.Count > 0)
        {
            return Json($"[{userId}] already in use");
        }
        return Json(true);
    }
    #endregion

    #region Authentication helper
    private static bool AuthenticateUser(string uid, string pw, out ClaimsPrincipal principal)
    {
        principal = null!;
        DataTable ds = DBUtl.GetTable(LOGIN_SQL, uid, pw);
        if (ds.Rows.Count == 1)
        {
            principal = new ClaimsPrincipal(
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

    #region Leave of Absence (LOA) view
    [Authorize(Roles = "admin, helpdesk")]
    public IActionResult LOA()
    {
        return View("LOA");
    }
    #endregion

    #region LOA post
    [Authorize(Roles = "admin, helpdesk")]
    [HttpPost]
    public IActionResult LOA(LeaveModel user)
    {
        ModelState.Remove("StaffId");

        if (!ModelState.IsValid)
        {
            foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
            {
                TempData["Message"] += error.ErrorMessage + " ";
            }
            TempData["MsgType"] = "danger";
            return View("LOA");
        }

        if (user.LeaveEndDate < user.LeaveStartDate)
        {
            TempData["Message"] = "End Date cannot be earlier than Start Date";
            TempData["MsgType"] = "danger";
            return View("LOA");
        }

        if (user.LeaveStartDate.Date < DateTime.Today)
        {
            TempData["Message"] = "Start Date cannot be in the past";
            TempData["MsgType"] = "danger";
            return View("LOA");
        }

        string userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? user.StaffId;

        string insert = @"INSERT INTO Leave(LeaveStartDate, LeaveEndDate, Reason, SubmittedBy) VALUES
                          ('{0:yyyy-MM-dd}', '{1:yyyy-MM-dd}', '{2}', '{3}')";
        int res = DBUtl.ExecSQL(insert, user.LeaveStartDate, user.LeaveEndDate, user.Reason, userId);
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
    #endregion

    #region View all leave
    [Authorize(Roles = "admin, helpdesk")]
    public IActionResult ViewLeave()
    {
        DataTable dt = DBUtl.GetTable("SELECT * FROM Leave ORDER BY LeaveStartDate DESC");
        return View("ViewLeave", dt.Rows);
    }
    #endregion

    #region Update LOA view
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
            TempData["Message"] = "Leave record not found";
            TempData["MsgType"] = "warning";
            return RedirectToAction("ViewLeave");
        }
    }
    #endregion

    #region Update LOA post
    [Authorize(Roles = "admin, helpdesk")]
    [HttpPost]
    public IActionResult UpdateLOA(LeaveModel user)
    {
        ModelState.Remove("StaffId");

        if (!ModelState.IsValid)
        {
            TempData["Message"] = "Invalid Input";
            TempData["MsgType"] = "warning";
            return View("UpdateLOA", user);
        }

        string update = @"UPDATE Leave SET LeaveStartDate='{1:yyyy-MM-dd}', LeaveEndDate='{2:yyyy-MM-dd}', Reason='{3}' WHERE LeaveID={0}";
        int res = DBUtl.ExecSQL(update, user.LeaveID, user.LeaveStartDate, user.LeaveEndDate, user.Reason);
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
    #endregion

    #region Delete LOA
    [Authorize(Roles = "admin")]
    public IActionResult DeleteLOA(int id)
    {
        DataTable ds = DBUtl.GetTable("SELECT * FROM Leave WHERE LeaveID={0}", id);
        if (ds.Rows.Count != 1)
        {
            TempData["Message"] = "Leave record does not exist";
            TempData["MsgType"] = "warning";
        }
        else
        {
            int res = DBUtl.ExecSQL("DELETE FROM Leave WHERE LeaveID={0}", id);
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

    #region Create Ad-Hoc Notification view
    [Authorize(Roles = "admin")]
    public IActionResult CreateNotif()
    {
        return View();
    }
    #endregion

    #region Create Ad-Hoc Notification post
    [Authorize(Roles = "admin")]
    [HttpPost]
    public IActionResult CreateNotif(AdHocModel adhoc)
    {
        if (!ModelState.IsValid)
        {
            TempData["Message"] = "Invalid Input";
            TempData["MsgType"] = "warning";
            return View("CreateNotif");
        }
        if (adhoc.NotifDate.Date < DateTime.Today)
        {
            TempData["Message"] = "Please enter a date that is today or later";
            TempData["MsgType"] = "warning";
            return View("CreateNotif");
        }

        string insert = @"INSERT INTO Adhoc(Title, NotifDate, NotifDesc) VALUES
                          ('{0}', '{1:yyyy-MM-dd HH:mm:ss}', '{2}')";
        int res = DBUtl.ExecSQL(insert, adhoc.Title, DateTime.Now, adhoc.NotifDesc);
        if (res == 1)
        {
            TempData["Message"] = "Notification Created";
            TempData["MsgType"] = "success";
        }
        else
        {
            TempData["Message"] = DBUtl.DB_Message;
            TempData["MsgType"] = "danger";
        }
        return RedirectToAction(REDIRECT_ACTN, REDIRECT_CNTR);
    }
    #endregion
}
