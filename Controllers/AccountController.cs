using C300.Models;
using C300.Repos;
using C300.Submissions;
using C300.Utils;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using RP.SOI.DotNet.Utils;
using System.Data;
using System.Security.Claims;

namespace C300.Controllers;

public class AccountController : Controller
{
    private readonly UserRepository _users;
    private readonly PasswordResetTokenRepository _tokens;
    private readonly NotificationRepository _notifications;
    private readonly LeaveRepository _leave;
    private readonly EmailService _email;
    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _config;

    public AccountController(
        UserRepository users,
        PasswordResetTokenRepository tokens,
        NotificationRepository notifications,
        LeaveRepository leave,
        EmailService email,
        IWebHostEnvironment env,
        IConfiguration config)
    {
        _users = users;
        _tokens = tokens;
        _notifications = notifications;
        _leave = leave;
        _email = email;
        _env = env;
        _config = config;
    }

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
    private const string REDIRECT_ACTN = "TicketIndex";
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
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginModel user)
    {
        var auth = await AuthenticateUserAsync(user.UserID, user.Password);
        if (!auth.Success || auth.Principal is null)
        {
            TempData["Message"] = "Incorrect User ID or Password";
            TempData["MsgType"] = "warning";
            return View(LOGIN_VIEW);
        }

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            auth.Principal,
            new AuthenticationProperties
            {
                IsPersistent = user.RememberMe
            });
        await _users.UpdateLastLoginAsync(user.UserID);

        if (TempData["ReturnUrl"] != null)
        {
            string returnUrl = TempData["ReturnUrl"]!.ToString()!;
            if (Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
        }
        return RedirectToAction(REDIRECT_ACTN, REDIRECT_CNTR);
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
    public async Task<IActionResult> Users(CancellationToken ct)
    {
        var list = await _users.GetUserAndHelpdeskAsync(ct);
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
    public async Task<IActionResult> UserRegister(UserModel usr, CancellationToken ct)
        {
            ModelState.Remove("UserRole");
            ModelState.Remove("UserPw2");

            if (!ModelState.IsValid)
            {
                TempData["Message"] = "Invalid Input";
                TempData["MsgType"] = "warning";
                return View("UserRegister");
            }


            if (await _users.ExistsByUserIdOrEmailAsync(usr.UserId, usr.Email, ct))
            {
                TempData["Message"] = "User ID or Email is already registered";
                TempData["MsgType"] = "warning";
                return View("UserRegister");
            }

            var newUser = new ApplicationUser
            {
                UserId = usr.UserId,
                UserPw = PasswordHasher.Hash(usr.UserPw),
                Email = usr.Email,
                MobileNo = usr.MobileNo,
                NationalId = string.Empty,
                UserRole = AppRole.User,
                School = usr.School,
                LastLogin = DateTime.UtcNow,
                IsAvailable = true,
                MustChangePassword = false
            };

            if (await _users.CreateAsync(newUser, ct))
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
    public async Task<IActionResult> StaffRegister(AdminModel staffmember, CancellationToken ct)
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

        if (await _users.ExistsByUserIdOrEmailAsync(staffmember.UserId, staffmember.Email, ct))
        {
            TempData["Message"] = "User ID or Email is already registered";
            TempData["MsgType"] = "warning";
            return View("StaffRegister");
        }

        var newUser = new ApplicationUser
        {
            UserId = staffmember.UserId,
            UserPw = PasswordHasher.Hash(staffmember.UserPw),
            Email = staffmember.Email,
            MobileNo = staffmember.MobileNo,
            NationalId = string.Empty,
            UserRole = AppRole.Helpdesk,
            School = string.Empty,
            LastLogin = DateTime.UtcNow,
            IsAvailable = true,
            MustChangePassword = false
        };

        if (await _users.CreateAsync(newUser, ct))
        {
            TempData["Message"] = "Staff Successfully Registered";
            TempData["MsgType"] = "success";
        }
        else
        {
            TempData["Message"] = "Staff could not be registered.";
            TempData["MsgType"] = "danger";
        }
        return RedirectToAction(REDIRECT_ACTN, REDIRECT_CNTR);
    }
    #endregion

    #region Delete user
    [Authorize(Roles = "admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        if (await _users.DeleteAsync(id, ct))
        {
            TempData["Message"] = "User Record Deleted";
            TempData["MsgType"] = "success";
        }
        else
        {
            TempData["Message"] = "User Record Not Found or Could Not Be Deleted";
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
    public async Task<IActionResult> VerifyUserID(string userId, CancellationToken ct)
    {
        var user = await _users.GetByUserIdAsync(userId, ct);
        if (user is not null)
        {
            return Json($"[{userId}] already in use");
        }
        return Json(true);
    }
    #endregion

    #region Authentication helper
    private async Task<(bool Success, ClaimsPrincipal? Principal)> AuthenticateUserAsync(string uid, string pw)
    {
        var user = await _users.GetByUserIdAsync(uid);
        if (user is null || !PasswordHasher.Verify(pw, user.UserPw))
            return (false, null);

        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(
                new Claim[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.UserId),
                    new Claim(ClaimTypes.Name, user.UserId),
                    new Claim(ClaimTypes.Role, user.UserRole.ToString().ToLowerInvariant())
                }, "Basic"
            )
        );
        return (true, principal);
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
    public async Task<IActionResult> LOA(LeaveModel user, CancellationToken ct)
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

        string userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        var request = new LeaveRequest
        {
            SubmittedById = userId,
            From = user.LeaveStartDate,
            To = user.LeaveEndDate,
            Reason = user.Reason,
            Status = LeaveStatus.Pending,
            SubmittedAt = DateTime.UtcNow
        };

        if (await _leave.CreateAsync(request, ct))
        {
            TempData["Message"] = "Leave has been applied";
            TempData["MsgType"] = "success";
        }
        else
        {
            TempData["Message"] = "Leave could not be applied.";
            TempData["MsgType"] = "danger";
        }
        return RedirectToAction("ViewLeave", "Account");
    }
    #endregion

    #region View all leave
    [Authorize(Roles = "admin, helpdesk")]
    public async Task<IActionResult> ViewLeave(CancellationToken ct)
    {
        var leaves = await _leave.GetAllAsync(ct);
        var list = leaves.Select(lr => new LeaveModel
        {
            LeaveID = lr.Pid,
            SubmittedBy = lr.SubmittedById,
            LeaveStartDate = lr.From,
            LeaveEndDate = lr.To,
            Reason = lr.Reason
        }).ToList();
        return View("ViewLeave", list);
    }
    #endregion

    #region Update LOA view
    [Authorize(Roles = "admin, helpdesk")]
    public async Task<IActionResult> UpdateLOA(string id, CancellationToken ct)
    {
        if (!int.TryParse(id, out var leaveId))
        {
            TempData["Message"] = "Leave record not found";
            TempData["MsgType"] = "warning";
            return RedirectToAction("ViewLeave");
        }

        var leave = await _leave.GetByIdAsync(leaveId, ct);
        if (leave is null)
        {
            TempData["Message"] = "Leave record not found";
            TempData["MsgType"] = "warning";
            return RedirectToAction("ViewLeave");
        }

        var user = new LeaveModel
        {
            LeaveID = leave.Pid,
            SubmittedBy = leave.SubmittedById,
            LeaveStartDate = leave.From,
            LeaveEndDate = leave.To,
            Reason = leave.Reason
        };
        return View(user);
    }
    #endregion

    #region Update LOA post
    [Authorize(Roles = "admin, helpdesk")]
    [HttpPost]
    public async Task<IActionResult> UpdateLOA(LeaveModel user, CancellationToken ct)
    {
        ModelState.Remove("StaffId");

        if (!ModelState.IsValid)
        {
            TempData["Message"] = "Invalid Input";
            TempData["MsgType"] = "warning";
            return View("UpdateLOA", user);
        }

        if (user.LeaveEndDate < user.LeaveStartDate)
        {
            TempData["Message"] = "End Date cannot be earlier than Start Date";
            TempData["MsgType"] = "danger";
            return View("UpdateLOA", user);
        }

        if (await _leave.UpdateDetailsAsync(user.LeaveID, user.LeaveStartDate, user.LeaveEndDate, user.Reason, ct))
        {
            TempData["Message"] = "Leave has been Updated";
            TempData["MsgType"] = "success";
        }
        else
        {
            TempData["Message"] = "Leave could not be updated.";
            TempData["MsgType"] = "danger";
        }
        return RedirectToAction("ViewLeave", "Account");
    }
    #endregion

    #region Delete LOA
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> DeleteLOA(int id, CancellationToken ct)
    {
        var leave = await _leave.GetByIdAsync(id, ct);
        if (leave is null)
        {
            TempData["Message"] = "Leave record does not exist";
            TempData["MsgType"] = "warning";
        }
        else if (await _leave.DeleteAsync(id, ct))
        {
            TempData["Message"] = "Leave Deleted";
            TempData["MsgType"] = "success";
        }
        else
        {
            TempData["Message"] = "Leave could not be deleted.";
            TempData["MsgType"] = "danger";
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

            #region Modern account workflow (PostgreSQL)

        [AllowAnonymous]
        [HttpGet]
        public IActionResult LoginV2()
        {
            return View("UserLoginV2", new LoginForm());
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LoginV2(LoginForm form, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return View("UserLoginV2", form);

            var user = await _users.GetByUserIdAsync(form.UserID, ct);
            if (user is null || user.IsAccountLocked || !PasswordHasher.Verify(form.Password, user.UserPw))
            {
                ModelState.AddModelError(string.Empty, "Invalid User ID or password.");
                return View("UserLoginV2", form);
            }

            await _users.UpdateLastLoginAsync(user.UserId, ct);

            var role = user.UserRole.ToString().ToLowerInvariant();
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UserId),
                new(ClaimTypes.Name, user.Email),
                new(ClaimTypes.Role, role)
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties { IsPersistent = form.RememberMe });

            if (user.MustChangePassword)
                TempData["Message"] = "You must change your password after first login. Use Forgot password if needed.";
            return RedirectToAction("Index", "Dashboard");
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View("ForgotPassword", new ForgotPasswordForm());
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordForm form, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return View("ForgotPassword", form);

            var userId = await _users.GetUserIdByEmailAsync(form.Email, ct);
            if (string.IsNullOrEmpty(userId))
            {
                TempData["Message"] = "If that email is registered, a reset link has been sent.";
                TempData["MsgType"] = "success";
                return RedirectToAction("LoginV2");
            }

            var token = Guid.NewGuid().ToString("N");
            var hash = PasswordHasher.Hash(token);
            var expiryMinutes = int.TryParse(_config["PasswordReset:TokenExpiryMinutes"], out var configured) ? configured : 30;
            if (!await _tokens.CreateAsync(form.Email, hash, expiryMinutes, ct))
            {
                TempData["Message"] = "Could not create the reset token.";
                TempData["MsgType"] = "danger";
                return View("ForgotPassword", form);
            }

            var baseUrl = _config["PasswordReset:BaseUrl"] ?? "http://localhost:5275";
            var resetUrl = $"{baseUrl}/Account/ResetPasswordWithToken?token={Uri.EscapeDataString(token)}&email={Uri.EscapeDataString(form.Email)}";
            try
            {
                await _email.NotifyPasswordResetAsync(form.Email, form.Email, resetUrl, ct);
            }
            catch
            {
                // Email is best-effort; Development shows the link for local testing.
            }

            if (_env.IsDevelopment())
                        {
                            ViewData["DemoResetLink"] = resetUrl;
                            TempData["Message"] = "If that email is registered, a reset link has been sent.";
                            TempData["MsgType"] = "success";
                            return View("ForgotPassword", form);
                        }

                        TempData["Message"] = "If that email is registered, a reset link has been sent.";
                        TempData["MsgType"] = "success";
                        return RedirectToAction("LoginV2");
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult ResetPasswordWithToken(string? token, string? email)
        {
            return View("ResetPasswordWithToken", new ResetPasswordForm
            {
                Token = token ?? string.Empty,
                Email = email ?? string.Empty
            });
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPasswordWithToken(ResetPasswordForm form, string? token = null, string? email = null, CancellationToken ct = default)
                {
                    if (!ModelState.IsValid)
                        return View("ResetPasswordWithToken", form);

                    var resetToken = await _tokens.GetValidTokenAsync(
                                    email ?? form.Email,
                                    token ?? form.Token,
                                    ct);
            if (resetToken is null)
            {
                ModelState.AddModelError(string.Empty, "This reset link is invalid or has expired.");
                return View("ResetPasswordWithToken", form);
            }

            var hash = PasswordHasher.Hash(form.NewPassword);
            if (!await _users.UpdatePasswordAsync(form.Email, hash, ct))
            {
                ModelState.AddModelError(string.Empty, "Could not update the password.");
                return View("ResetPasswordWithToken", form);
            }

            await _tokens.MarkUsedAsync(resetToken.Pid, ct);
            TempData["Message"] = "Password updated. You can log in now.";
            TempData["MsgType"] = "success";
            return RedirectToAction("LoginV2");
        }

        [Authorize(Roles = "admin")]
        [HttpGet]
        public async Task<IActionResult> UsersV2(CancellationToken ct)
        {
            var users = await _users.GetAllAsync(ct);
            return View("UsersV2", users);
        }

        [Authorize(Roles = "admin")]
        [HttpGet]
        public IActionResult CreateNotificationForm()
        {
            return View("CreateNotificationForm", new NotificationForm());
        }

        [Authorize(Roles = "admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateNotificationForm(NotificationForm form, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return View("CreateNotificationForm", form);

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
            var notification = new Notification
            {
                Type = NotificationType.System,
                Title = form.Title,
                Body = form.Body,
                StartsAt = form.StartsAt,
                ExpiresAt = form.ExpiresAt,
                PinPriority = form.PinPriority,
                IsActive = true,
                CreatedById = userId
            };

            await _notifications.CreateForAllAsync(notification, ct);
            TempData["Message"] = "Notification posted to all users.";
            TempData["MsgType"] = "success";
            return RedirectToAction("Notifications");
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Notifications(CancellationToken ct)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
            var notifications = await _notifications.GetForUserAsync(userId, ct);
            return View("Notifications", notifications);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkNotificationRead(int id, CancellationToken ct)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
            await _notifications.MarkReadAsync(userId, id, ct);
            return RedirectToAction("Notifications");
        }

        [Authorize(Roles = "admin, helpdesk")]
        [HttpGet]
        public async Task<IActionResult> LeaveRequests(CancellationToken ct)
        {
            var leaves = await _leave.GetAllAsync(ct);
            return View("LeaveRequests", leaves);
        }

        [Authorize(Roles = "admin, helpdesk")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReviewLeave(int id, LeaveStatus status, string? notes, CancellationToken ct)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
            if (!await _leave.UpdateStatusAsync(id, status, userId, notes, ct))
            {
                TempData["Message"] = "Leave request could not be updated.";
                TempData["MsgType"] = "danger";
                return RedirectToAction("LeaveRequests");
            }

            TempData["Message"] = "Leave request updated.";
            TempData["MsgType"] = "success";
            return RedirectToAction("LeaveRequests");
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> MyLeaveRequest(CancellationToken ct)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
            var all = await _leave.GetAllAsync(ct);
                    var mine = all.Where(leave => leave.SubmittedById == userId).ToList();
                    return View("MyLeaveRequest", new MyLeaveRequestViewModel { Leaves = mine });
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MyLeaveRequest(LeaveRequestForm form, CancellationToken ct)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
            if (!ModelState.IsValid || form.To < form.From)
            {
                TempData["Message"] = "Check your leave dates.";
                TempData["MsgType"] = "warning";
                return RedirectToAction("MyLeaveRequest");
            }

            var request = new LeaveRequest
                        {
                            SubmittedById = userId,
                            From = DateTime.SpecifyKind(form.From, DateTimeKind.Utc),
                            To = DateTime.SpecifyKind(form.To, DateTimeKind.Utc),
                            Reason = form.Reason,
                            Status = LeaveStatus.Pending
                        };

            if (!await _leave.CreateAsync(request, ct))
            {
                TempData["Message"] = "Leave request could not be submitted.";
                TempData["MsgType"] = "danger";
                return RedirectToAction("MyLeaveRequest");
            }

            TempData["Message"] = "Leave request submitted.";
            TempData["MsgType"] = "success";
            return RedirectToAction("MyLeaveRequest");
        }

        #endregion
    }
