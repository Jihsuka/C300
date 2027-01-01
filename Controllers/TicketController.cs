using System.Text;
using C300.Models;
using C300.Repos;
using C300.Services;
using C300.Submissions;
using C300.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RP.SOI.DotNet.Utils;
using System.Data;
using System.Security.Claims;

namespace C300.Controllers;

public class TicketController : Controller
{
    private readonly TicketRepository _tickets;
    private readonly TicketCommentRepository _comments;
    private readonly TicketAttachmentRepository _attachments;
    private readonly TicketHistoryRepository _history;
    private readonly UserRepository _users;
    private readonly LeaveRepository _leave;
    private readonly TicketAssignmentService _assignment;
    private readonly NotificationRepository _notifications;
    private readonly EmailService _email;
    private readonly KnowledgeArticleRepository _knowledge;
    private readonly EmailTemplateRepository _templates;
    private readonly CsatSurveyRepository _surveys;
    private readonly AuditLogRepository _audit;
    private readonly OperationsReportRepository _operations;
    private readonly EnterpriseRepository _enterprise;
    private readonly FileUploadGuard _uploads;
    private readonly IWebHostEnvironment _env;

    public TicketController(
        TicketRepository tickets,
        TicketCommentRepository comments,
        TicketAttachmentRepository attachments,
        TicketHistoryRepository history,
        UserRepository users,
        LeaveRepository leave,
        TicketAssignmentService assignment,
        NotificationRepository notifications,
        EmailService email,
        KnowledgeArticleRepository knowledge,
        EmailTemplateRepository templates,
        CsatSurveyRepository surveys,
        AuditLogRepository audit,
        OperationsReportRepository operations,
        EnterpriseRepository enterprise,
        FileUploadGuard uploads,
        IWebHostEnvironment env)
    {
        _tickets = tickets;
        _comments = comments;
        _attachments = attachments;
        _history = history;
        _users = users;
        _leave = leave;
        _assignment = assignment;
        _notifications = notifications;
        _email = email;
        _knowledge = knowledge;
        _templates = templates;
        _surveys = surveys;
        _audit = audit;
        _operations = operations;
        _enterprise = enterprise;
        _uploads = uploads;
        _env = env;
    }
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
        // The PostgreSQL-backed ticket list is the supported home page. Keep this
        // route as a redirect so old links/bookmarks still land on the working UI.
        return RedirectToAction("TicketIndex");
    }
    #endregion

    #region Create ticket view
    [Authorize]
    public IActionResult Create()
    {
        return RedirectToAction("CreateTicket");
    }
    #endregion

    #region Create ticket post
    [Authorize]
    [HttpPost]
    public IActionResult Create(TicketModel ticket)
    {
        return RedirectToAction("CreateTicket");
    }
    #endregion

    #region Update ticket view
    [Authorize(Roles = "admin, helpdesk")]
    public IActionResult Update(string id)
    {
        if (int.TryParse(id, out var ticketId))
        {
            return RedirectToAction("TicketDetail", new { id = ticketId });
        }

        TempData["Message"] = "Ticket not found";
        TempData["MsgType"] = "warning";
        return RedirectToAction("TicketIndex");
    }
    #endregion

    #region Update ticket post
    [Authorize(Roles = "admin, helpdesk")]
    [HttpPost]
    public IActionResult Update(TicketModel ticket)
    {
        if (ticket.PID > 0)
        {
            return RedirectToAction("TicketDetail", new { id = ticket.PID });
        }

        TempData["Message"] = "Ticket not found";
        TempData["MsgType"] = "warning";
        return RedirectToAction("TicketIndex");
    }
    #endregion

    #region Delete ticket
    [Authorize(Roles = "admin, helpdesk")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var ticket = await _tickets.GetByIdAsync(id, ct);
        if (ticket is null)
        {
            TempData["Message"] = "Ticket does not exist";
            TempData["MsgType"] = "warning";
        }
        else if (await _tickets.DeleteAsync(id, ct))
        {
            TempData["Message"] = "Ticket Deleted";
            TempData["MsgType"] = "success";
        }
        else
        {
            TempData["Message"] = "Ticket could not be deleted";
            TempData["MsgType"] = "danger";
        }
        return RedirectToAction("TicketIndex");
    }
    #endregion

    #region View ticket (helpdesk/admin list view)
    [Authorize(Roles = "admin, helpdesk")]
    public IActionResult ViewTicket()
    {
        return RedirectToAction("Index");
    }
    #endregion

    #region Solution view
    [Authorize]
    public IActionResult Solution(int id)
    {
        if (id <= 0) return NotFound();
        return RedirectToAction("TicketDetail", new { id });
    }
    #endregion

    #region Solution Update view
    [Authorize(Roles = "admin, helpdesk")]
    public IActionResult SolutionUpdate(string id)
    {
        if (int.TryParse(id, out var ticketId))
        {
            return RedirectToAction("TicketDetail", new { id = ticketId });
        }

        TempData["Message"] = "Solution not found";
        TempData["MsgType"] = "warning";
        return RedirectToAction("TicketIndex");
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

        //No helpdesk available – ticket will have empty Assigned field
        TempData["Message"] = "No helpdesk staff are currently available. Ticket created unassigned.";
        TempData["MsgType"] = "warning";
        return "";
    }
    #endregion

    #region Email confirmation helpers
    private string? GetUserEmail(string userId)
    {
        if (string.IsNullOrEmpty(userId)) return null;

        List<UserModel> users = DBUtl.GetList<UserModel>(
            "SELECT * FROM ITuser WHERE UserId='{0}'", userId);

        return users.Count == 1 ? users[0].Email : null;
    }

    private bool SendTicketConfirmationEmail(string toEmail, string subject, string body)
    {
        if (string.IsNullOrEmpty(toEmail)) return false;

        try
        {
            bool success = EmailUtl.SendEmail(toEmail, subject, body, out string? error);
            if (!success && !string.IsNullOrEmpty(error))
            {
                TempData["EmailInfo"] = $"Could not send confirmation email: {error}";
                TempData["MsgType1"] = "warning";
            }
            return success;
        }
        catch
        {
            TempData["EmailInfo"] = "Could not send confirmation email.";
            TempData["MsgType1"] = "warning";
            return false;
        }
    }
    #endregion

        #region Modern ticket workflow (PostgreSQL)

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> TicketIndex(
            string? status,
            string? search,
            string? priority,
            string? category,
            string? assignedTo,
            int? savedViewId,
            string? saveViewName,
            string? loadView,
            CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();

            var isHelpdesk = user.UserRole == AppRole.Helpdesk;
            var isAdmin = user.UserRole == AppRole.Admin;
            var isStaff = isHelpdesk || isAdmin;

            var statusValue = status;
            var priorityValue = priority;
            var categoryValue = category;
            var assignedValue = NormalizeAssignedTo(assignedTo);
            int? savedId = savedViewId;

            if (savedViewId.HasValue
                && await _tickets.GetSavedViewAsync(user.UserId, savedViewId.Value, ct) is SavedView saved)
            {
                statusValue = saved.Status;
                priorityValue = saved.Priority;
                categoryValue = saved.Category;
                assignedValue = NormalizeAssignedTo(saved.AssignedTo);
                search = saved.Search;
                savedId = saved.Pid;
            }

            if (!string.IsNullOrWhiteSpace(saveViewName))
            {
                if (string.IsNullOrWhiteSpace(statusValue)
                    && string.IsNullOrWhiteSpace(priorityValue)
                    && string.IsNullOrWhiteSpace(categoryValue)
                    && string.IsNullOrWhiteSpace(assignedValue)
                    && string.IsNullOrWhiteSpace(search))
                {
                    TempData["Message"] = "Add a filter before saving a view.";
                    TempData["MsgType"] = "warning";
                    return RedirectToAction("TicketIndex", new
                    {
                        status = statusValue,
                        search = search,
                        priority = priorityValue,
                        category = categoryValue,
                        assignedTo = assignedTo
                    });
                }

                var newView = new SavedView
                {
                    Name = saveViewName.Trim(),
                    Status = statusValue,
                    Priority = priorityValue,
                    Category = categoryValue,
                    AssignedTo = assignedValue,
                    Search = search
                };

                if (await _tickets.SaveSavedViewAsync(user.UserId, newView, ct))
                {
                    TempData["Message"] = "Saved view updated.";
                    TempData["MsgType"] = "success";
                }
                else
                {
                    TempData["Message"] = "The saved view could not be saved.";
                    TempData["MsgType"] = "warning";
                }

                return RedirectToAction("TicketIndex", new
                {
                    status = statusValue,
                    search = search,
                    priority = priorityValue,
                    category = categoryValue,
                    assignedTo = assignedTo
                });
            }


            var tickets = await _tickets.GetForUserAsync(
                user.UserId,
                isHelpdesk,
                isAdmin,
                ParseStatus(statusValue),
                search,
                1,
                50,
                priorityValue,
                categoryValue,
                assignedValue,
                ct);

            var available = await _users.GetAvailableHelpdeskAsync(Array.Empty<string>(), ct);
            var onLeave = (await _leave.GetActiveLeaveIdsAsync(ct)).ToHashSet(StringComparer.Ordinal);
            var loads = await _tickets.GetHelpdeskLoadAsync(ct);
            var candidates = available
                .Where(helpdesk => !onLeave.Contains(helpdesk.UserId))
                .Select(helpdesk => new HelpdeskCandidate
                {
                    UserId = helpdesk.UserId,
                    DisplayName = helpdesk.Email,
                    OpenTicketCount = loads.GetValueOrDefault(helpdesk.UserId),
                    IsAvailable = helpdesk.IsAvailable,
                    IsOnLeave = false
                })
                .ToList();

            var model = new TicketIndexViewModel
            {
                Tickets = tickets,
                SavedViews = await _tickets.GetSavedViewsAsync(user.UserId, ct),
                AvailableHelpdesks = candidates,
                CanManage = isStaff,
                Status = statusValue,
                Search = search,
                Priority = priorityValue,
                Category = categoryValue,
                AssignedTo = assignedValue,
                SavedViewId = savedId
            };

            return View(model);
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> CreateTicket(string? category, CancellationToken ct)
        {
            var model = new TicketForm();
            if (Enum.TryParse<CategoryType>(category, ignoreCase: true, out var selected))
                model.Category = selected;
            model.Suggestions = await _knowledge.GetSuggestionsAsync(new Ticket { Category = model.Category }, 5, ct);
            return View(model);
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> ServiceCatalog(CancellationToken ct)
        {
            return View(await _enterprise.GetServicesAsync(ct));
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateTicket(TicketForm form, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return View("CreateTicket", form);

            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();

            var description = form.Description;
            if (!string.IsNullOrWhiteSpace(form.Notes))
                description += "\n\nAdditional notes:\n" + form.Notes;

            var ticket = new Ticket
            {
                Title = form.Title,
                Description = description,
                Category = form.Category,
                Priority = form.Priority,
                Impact = form.Impact,
                Urgency = form.Urgency,
                Location = form.Location ?? string.Empty,
                AssetTag = form.AssetTag,
                CiId = form.CiId,
                CustomFields = CustomFields.Parse(form.CustomFieldsText),
                SubmittedById = user.UserId,
                SubmittedAt = DateTime.UtcNow,
                LastUpdatedAt = DateTime.UtcNow
            };

            var created = await _tickets.CreateAsync(ticket, ct);
            await AuditAsync("ticket", created.Pid, "TicketCreated", user.UserId, form.Title, ct);
            var assignedHelpdesk = await AssignBestHelpdeskAsync(ct, ticket.Category.ToString(), ticket.Priority.ToString());
            if (assignedHelpdesk is not null)
            {
                if (await _tickets.AssignWithHistoryAsync(created.Pid, assignedHelpdesk, user.UserId, ct))
                {
                    var updated = await _tickets.GetByIdAsync(created.Pid, ct);
                    if (updated is not null)
                        await NotifyTicketChangedAsync(updated, TicketStatus.Open, null, "Assigned to helpdesk.", user.UserId, ct);
                }
            }

            if (form.Attachment is { Length: > 0 } file)
            {
                if (!await SaveAttachmentAsync(created.Pid, user.UserId, file, ct))
                {
                    TempData["Message"] = "Ticket created, but the attachment was not saved.";
                    TempData["MsgType"] = "warning";
                }
            }

            TempData["Message"] = "Ticket created.";
            TempData["MsgType"] = "success";
            return RedirectToAction("TicketDetail", new { id = created.Pid });
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> TicketDetail(int id, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();

            var ticket = await _tickets.GetByIdAsync(id, ct);
            if (ticket is null) return NotFound();
            if (!CanAccess(user, ticket)) return Forbid();

            var isStaff = CanManage(user);
            var comments = await _comments.GetForTicketAsync(id, isStaff, ct);
            var attachments = await _attachments.GetForTicketAsync(id, ct);
            var history = await _history.GetForTicketAsync(id, ct);

            var available = await _users.GetAvailableHelpdeskAsync(Array.Empty<string>(), ct);
            var onLeave = (await _leave.GetActiveLeaveIdsAsync(ct)).ToHashSet(StringComparer.Ordinal);
            var loads = await _tickets.GetHelpdeskLoadAsync(ct);
            var candidates = available
                .Where(helpdesk => !onLeave.Contains(helpdesk.UserId))
                .Select(helpdesk => new HelpdeskCandidate
                {
                    UserId = helpdesk.UserId,
                    DisplayName = helpdesk.Email,
                    OpenTicketCount = loads.GetValueOrDefault(helpdesk.UserId),
                    IsAvailable = helpdesk.IsAvailable,
                    IsOnLeave = false
                })
                .ToList();

            var links = await _tickets.GetLinksAsync(id, ct);
            var model = new TicketDetailViewModel
            {
                Ticket = ticket,
                Comments = comments,
                Attachments = attachments,
                History = history,
                AvailableHelpdesks = candidates,
                AllowedStatuses = TicketWorkflow.GetAllowedStatuses(ticket.Category, ticket.Status),
                CanManage = isStaff,
                Links = links,
                Suggestions = await _knowledge.GetSuggestionsAsync(ticket, 5, ct),
                LinkedArticles = await _knowledge.GetLinksForTicketAsync(id, ct),
                EmailTemplates = await _templates.GetPublishedAsync(ct),
                CsatSurvey = await _surveys.GetByTicketIdAsync(id, ct),
                KnowledgeLinkForm = new KnowledgeLinkForm { TicketId = id },
                TriageForm = new TriageForm
                {
                    TicketId = id,
                    Impact = ticket.Impact,
                    Urgency = ticket.Urgency,
                    Location = ticket.Location,
                    AssetTag = ticket.AssetTag,
                    CiId = ticket.CiId,
                    CustomFieldsText = string.Join("\n", ticket.CustomFields.Select(field => $"{field.Key}: {field.Value}"))
                },
                AssignHelpdeskId_Open = new AssignHelpdeskForm { TicketId = id },
                AssignHelpdeskId_Close = new AssignHelpdeskForm { TicketId = id },
                NewComment = new TicketCommentForm { TicketId = id },
                NewStatus = new StatusTransitionForm { TicketId = id, ProposedStatus = ticket.Status }
            };

            return View(model);
        }

        public async Task<IActionResult> KnowledgeIndex(string? search, string? category, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();

            var articles = await _knowledge.GetPublishedAsync(search, category, ct);
            if (!string.IsNullOrWhiteSpace(search))
                await _knowledge.LogSearchAsync(search, articles.Count, ct);

            return View(new KnowledgeIndexViewModel
            {
                Articles = articles,
                Search = search,
                Category = category,
                CanManage = CanManage(user),
                TopSearches = await _knowledge.GetSearchTrendsAsync(ct),
                NoResultSearches = await _knowledge.GetNoResultSearchesAsync(ct)
            });
        }

        public async Task<IActionResult> KnowledgeDetail(int id, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();

            var article = await _knowledge.GetAsync(id, CanManage(user), ct);
            if (article is null) return NotFound();

            return View(new KnowledgeDetailViewModel
            {
                Article = article,
                LinkedTickets = await _knowledge.GetTicketsForArticleAsync(id, ct),
                Feedback = await _knowledge.GetFeedbackAsync(id, ct),
                FeedbackForm = new KnowledgeFeedbackForm { ArticleId = id },
                CanManage = CanManage(user)
            });
        }

        public async Task<IActionResult> KnowledgeCreate(CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();
            if (!CanManage(user)) return Forbid();

            return View("KnowledgeForm", new KnowledgeArticleForm());
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KnowledgeCreate(KnowledgeArticleForm form, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();
            if (!CanManage(user)) return Forbid();

            if (string.IsNullOrWhiteSpace(form.Title) || string.IsNullOrWhiteSpace(form.Body))
            {
                TempData["Message"] = "Title and body are required.";
                TempData["MsgType"] = "warning";
                return View("KnowledgeForm", form);
            }

            var article = new KnowledgeArticle
            {
                Title = form.Title.Trim(),
                Body = form.Body,
                Category = string.IsNullOrWhiteSpace(form.Category) ? "General" : form.Category.Trim(),
                IsPublished = form.IsPublished,
                ExpiresOn = form.ExpiresOn ?? DateTime.UtcNow.AddYears(2),
                CreatedById = user.UserId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var newPid = await _knowledge.CreateAsync(article, ct);
            if (newPid is null)
            {
                TempData["Message"] = "The article could not be created.";
                TempData["MsgType"] = "warning";
                return View("KnowledgeForm", form);
            }

            TempData["Message"] = "Knowledge article created.";
            TempData["MsgType"] = "success";
            return RedirectToAction("KnowledgeDetail", new { id = newPid.Value });
        }

        public async Task<IActionResult> KnowledgeEdit(int id, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();
            if (!CanManage(user)) return Forbid();

            var article = await _knowledge.GetAsync(id, true, ct);
            if (article is null) return NotFound();

            return View("KnowledgeForm", new KnowledgeArticleForm
            {
                Pid = article.Pid,
                Title = article.Title,
                Body = article.Body,
                Category = article.Category,
                IsPublished = article.IsPublished
            });
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KnowledgeEdit(KnowledgeArticleForm form, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();
            if (!CanManage(user)) return Forbid();

            var article = await _knowledge.GetAsync(form.Pid, true, ct);
            if (article is null) return NotFound();

            if (string.IsNullOrWhiteSpace(form.Title) || string.IsNullOrWhiteSpace(form.Body))
            {
                TempData["Message"] = "Title and body are required.";
                TempData["MsgType"] = "warning";
                return View("KnowledgeForm", form);
            }

            article.Title = form.Title.Trim();
            article.Body = form.Body;
            article.Category = string.IsNullOrWhiteSpace(form.Category) ? "General" : form.Category.Trim();
            article.IsPublished = form.IsPublished;
            article.ExpiresOn = form.ExpiresOn ?? article.ExpiresOn ?? DateTime.UtcNow.AddYears(2);
            article.UpdatedAt = DateTime.UtcNow;

            if (!await _knowledge.UpdateAsync(article, ct))
            {
                TempData["Message"] = "The article could not be updated.";
                TempData["MsgType"] = "warning";
                return View("KnowledgeForm", form);
            }

            TempData["Message"] = "Knowledge article updated.";
            TempData["MsgType"] = "success";
            return RedirectToAction("KnowledgeDetail", new { id = article.Pid });
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KnowledgeFeedback(KnowledgeFeedbackForm form, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();

            var article = await _knowledge.GetAsync(form.ArticleId, CanManage(user), ct);
            if (article is null) return NotFound();
            if (!article.IsPublished && !CanManage(user)) return Forbid();
            if (form.Rating < 1 || form.Rating > 5)
            {
                TempData["Message"] = "Choose a rating from 1 to 5.";
                TempData["MsgType"] = "warning";
                return RedirectToAction("KnowledgeDetail", new { id = form.ArticleId });
            }

            var feedback = new KnowledgeFeedback
            {
                ArticleId = form.ArticleId,
                TicketId = form.TicketId is > 0 ? form.TicketId : null,
                Rating = form.Rating,
                Comment = string.IsNullOrWhiteSpace(form.Comment) ? null : form.Comment.Trim(),
                CreatedAt = DateTime.UtcNow
            };
            if (!await _knowledge.AddFeedbackAsync(feedback, ct))
            {
                TempData["Message"] = "The feedback could not be saved.";
                TempData["MsgType"] = "warning";
                return RedirectToAction("KnowledgeDetail", new { id = form.ArticleId });
            }

            return RedirectToAction("KnowledgeDetail", new { id = form.ArticleId });
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KnowledgePublish(int id, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();
            if (!CanManage(user)) return Forbid();

            var article = await _knowledge.GetAsync(id, true, ct);
            if (article is null) return NotFound();

            if (!await _knowledge.SetPublishedAsync(id, !article.IsPublished, ct))
            {
                TempData["Message"] = "The publication state could not be changed.";
                TempData["MsgType"] = "warning";
                return RedirectToAction("KnowledgeDetail", new { id });
            }

            TempData["Message"] = article.IsPublished ? "Knowledge article unpublished." : "Knowledge article published.";
            TempData["MsgType"] = "success";
            return RedirectToAction("KnowledgeDetail", new { id });
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KnowledgeDelete(int id, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();
            if (!CanManage(user)) return Forbid();

            if (!await _knowledge.DeleteAsync(id, ct))
            {
                TempData["Message"] = "The article could not be deleted.";
                TempData["MsgType"] = "warning";
                return RedirectToAction("KnowledgeIndex");
            }

            TempData["Message"] = "Knowledge article deleted.";
            TempData["MsgType"] = "success";
            return RedirectToAction("KnowledgeIndex");
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LinkKnowledgeArticle(KnowledgeLinkForm form, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();

            var ticket = await _tickets.GetByIdAsync(form.TicketId, ct);
            if (ticket is null) return NotFound();
            if (!CanAccess(user, ticket) || !CanManage(user)) return Forbid();

            var article = await _knowledge.GetAsync(form.ArticleId, true, ct);
            if (article is null) return NotFound();

            if (!await _knowledge.LinkTicketAsync(form.TicketId, form.ArticleId, user.UserId, ct))
            {
                TempData["Message"] = "That article could not be linked (check the IDs or whether it is already linked).";
                TempData["MsgType"] = "warning";
                return RedirectToAction("TicketDetail", new { id = form.TicketId });
            }

            TempData["Message"] = $"Knowledge article #{form.ArticleId} linked.";
            TempData["MsgType"] = "success";
            return RedirectToAction("TicketDetail", new { id = form.TicketId });
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendCsat(int ticketId, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();
            if (!CanManage(user)) return Forbid();

            var ticket = await _tickets.GetByIdAsync(ticketId, ct);
            if (ticket is null) return NotFound();
            if (!CanAccess(user, ticket)) return Forbid();

            var survey = await _surveys.GetOrCreateByTicketAsync(ticketId, ct);
            if (survey.SubmittedAt is not null)
            {
                TempData["Message"] = "This ticket already has a submitted CSAT survey.";
                TempData["MsgType"] = "warning";
                return RedirectToAction("TicketDetail", new { id = ticketId });
            }

            var submitter = await _users.GetByUserIdAsync(ticket.SubmittedById, ct);
            if (submitter is null || string.IsNullOrWhiteSpace(submitter.Email))
            {
                TempData["Message"] = "The submitter has no email address, so the survey could not be sent.";
                TempData["MsgType"] = "warning";
                return RedirectToAction("TicketDetail", new { id = ticketId });
            }

            var url = Url.Action("CsatSurvey", "Ticket", new { token = survey.Token }, Request.Scheme);
            var subject = $"[Ticket #{ticket.Pid}] How was your experience?";
            var body = $"Hello,\n\nPlease take a quick survey about your recent support request:\n\n{url}\n\nThank you.";
            if (!await _email.SendAsync(submitter.Email, subject, body, body, ct))
            {
                TempData["Message"] = "The survey email could not be sent. Check the SMTP configuration; the survey link is still available on this ticket.";
                TempData["MsgType"] = "danger";
                return RedirectToAction("TicketDetail", new { id = ticketId });
            }

            await _surveys.MarkSentAsync(survey.Pid, ct);
            await AuditAsync("ticket", ticketId, "CsatSent", user.UserId, survey.Token, ct);
            TempData["Message"] = "CSAT survey emailed.";
            TempData["MsgType"] = "success";
            return RedirectToAction("TicketDetail", new { id = ticketId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GenerateStatusLink(int ticketId, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();

            var ticket = await _tickets.GetByIdAsync(ticketId, ct);
            if (ticket is null) return NotFound();
            if (!CanAccess(user, ticket)) return Forbid();

            if (string.IsNullOrWhiteSpace(ticket.ShareToken))
            {
                var token = Guid.NewGuid().ToString("N");
                if (await _tickets.SetShareTokenAsync(ticketId, token, ct))
                {
                    await AuditAsync("ticket", ticketId, "StatusLinkCreated", user.UserId, token, ct);
                    TempData["Message"] = "Secure status link created.";
                    TempData["MsgType"] = "success";
                }
                else
                {
                    TempData["Message"] = "The status link could not be created.";
                    TempData["MsgType"] = "warning";
                }
            }

            return RedirectToAction("TicketDetail", new { id = ticketId });
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> TicketStatusPage(string token, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(token)) return NotFound();
            var ticket = await _tickets.GetByShareTokenAsync(token, ct);
            if (ticket is null) return NotFound();

            return View(new TicketStatusViewModel
            {
                TicketId = ticket.Pid,
                Status = ticket.Status,
                Priority = ticket.Priority,
                Category = ticket.Category,
                SubmittedAt = ticket.SubmittedAt,
                LastUpdatedAt = ticket.LastUpdatedAt,
                ResolvedAt = ticket.ResolvedAt
            });
        }

        public async Task<IActionResult> CsatSurvey(string token, CancellationToken ct)
        {
            var survey = await _surveys.GetByTokenAsync(token, ct);
            if (survey is null) return NotFound();
            return View(survey);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CsatSubmit(CsatSurveyForm form, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(form.Token))
                return RedirectToAction("CsatSurvey", new { token = form.Token });

            if (!form.Skip && (form.Score is null || form.Score < 1 || form.Score > 5))
                return RedirectToAction("CsatSurvey", new { token = form.Token });

            if (!await _surveys.SubmitAsync(form.Token, form.Score, form.WasResolved, form.Comment, form.Skip, ct))
                return RedirectToAction("CsatSurvey", new { token = form.Token });

            return RedirectToAction("CsatSurvey", new { token = form.Token });
        }

        public async Task<IActionResult> CsatReport(CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();
            if (!CanManage(user)) return Forbid();

            return View(await _surveys.GetReportAsync(ct));
        }

        private async Task AuditAsync(string entityType, int entityId, string action, string? userId, string? details, CancellationToken ct)
        {
            await _audit.LogAsync(entityType, entityId, action, userId, details, ct);
        }

        public async Task<IActionResult> AuditLog(CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();
            if (!CanManage(user)) return Forbid();

            return View(new AuditLogViewModel { Events = await _audit.GetRecentAsync(200, ct) });
        }

        public async Task<IActionResult> AuditLogCsv(CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();
            if (!CanManage(user)) return Forbid();

            var rows = await _audit.GetAllAsync(ct);
            var sb = new StringBuilder();
            sb.AppendLine("Id,EntityType,EntityId,Action,UserId,Details,CreatedAt");
            foreach (var row in rows)
            {
                sb.Append(row.Pid).Append(',')
                  .Append(Csv(row.EntityType)).Append(',')
                  .Append(row.EntityId).Append(',')
                  .Append(Csv(row.Action)).Append(',')
                  .Append(Csv(row.UserId)).Append(',')
                  .Append(Csv(row.Details)).Append(',')
                  .Append(row.CreatedAt.ToUniversalTime().ToString("O")).AppendLine();
            }

            return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", $"audit-{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
        }

        public async Task<IActionResult> OperationsReport(CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();
            if (!CanManage(user)) return Forbid();

            return View(await _operations.GetAsync(ct));
        }

        private static string Csv(string? value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            var escaped = value.Replace("\"", "\"\"");
            return escaped.Contains(',') || escaped.Contains('"') || escaped.Contains('\n') || escaped.Contains('\r')
                ? $"\"{escaped}\""
                : escaped;
        }

        public async Task<IActionResult> SendTicketEmail(TicketEmailForm form, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();
            if (!CanManage(user)) return Forbid();

            var ticket = await _tickets.GetByIdAsync(form.TicketId, ct);
            if (ticket is null) return NotFound();

            var template = await _templates.GetByCodeAsync(form.TemplateCode, true, ct);
            if (template is null)
            {
                TempData["Message"] = "Email template not found.";
                TempData["MsgType"] = "warning";
                return RedirectToAction("TicketDetail", new { id = form.TicketId });
            }

            var submitter = await _users.GetByUserIdAsync(ticket.SubmittedById, ct);
            var assignee = string.IsNullOrEmpty(ticket.AssignedHelpdeskId)
                ? null
                : await _users.GetByUserIdAsync(ticket.AssignedHelpdeskId, ct);
            var recipient = form.Recipient == "assignee" ? assignee?.Email : submitter?.Email;
            if (string.IsNullOrWhiteSpace(recipient))
            {
                TempData["Message"] = "No recipient email is available for this ticket.";
                TempData["MsgType"] = "warning";
                return RedirectToAction("TicketDetail", new { id = form.TicketId });
            }

            var subject = template.Subject
                .Replace("{0}", ticket.Pid.ToString())
                .Replace("{1}", ticket.Title);
            var body = template.Body
                .Replace("{0}", ticket.Pid.ToString())
                .Replace("{1}", ticket.Title)
                .Replace("{2}", ticket.Status.ToString());

            if (!await _email.SendAsync(recipient, subject, body, body, ct))
            {
                TempData["Message"] = "The email could not be sent. Check the SMTP configuration in appsettings and try again.";
                TempData["MsgType"] = "danger";
                return RedirectToAction("TicketDetail", new { id = form.TicketId });
            }

            await AuditAsync("ticket", form.TicketId, "EmailSent", user.UserId, form.TemplateCode, ct);
            TempData["Message"] = "Email sent.";
            TempData["MsgType"] = "success";
            return RedirectToAction("TicketDetail", new { id = form.TicketId });
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> IngestEmail(CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();
            if (!CanManage(user)) return Forbid();

            return View();
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IngestEmail(InboundEmailForm form, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();
            if (!CanManage(user)) return Forbid();

            var senderId = await _users.GetUserIdByEmailAsync(form.From.Trim(), ct);
            if (senderId is null)
            {
                TempData["Message"] = "The sender is not a registered user, so no ticket was created.";
                TempData["MsgType"] = "warning";
                return View(form);
            }

            var existingTicketId = EmailSubjectParser.ExtractTicketId(form.Subject);
            if (existingTicketId is int ticketId)
            {
                var replyTicket = await _tickets.GetByIdAsync(ticketId, ct);
                if (replyTicket is null || !CanAccess(user, replyTicket)) return NotFound();

                var comment = new TicketComment
                {
                    TicketId = replyTicket.Pid,
                    AuthorId = senderId,
                    AuthorName = form.From.Trim(),
                    AuthorRole = user.UserRole,
                    Body = form.Body,
                    PostedAt = DateTime.UtcNow,
                    IsInternal = false,
                    MessageId = form.MessageId,
                    InReplyTo = form.InReplyTo
                };

                if (!await _comments.CreateAsync(comment, ct))
                {
                    TempData["Message"] = "The email reply could not be saved as a comment.";
                    TempData["MsgType"] = "danger";
                    return RedirectToAction("TicketDetail", new { id = ticketId });
                }

                var replyUpdated = await _tickets.GetByIdAsync(replyTicket.Pid, ct);
                if (replyUpdated is not null)
                    await NotifyTicketChangedAsync(replyUpdated, replyTicket.Status, null, "Inbound email reply received.", user.UserId, ct);

                TempData["Message"] = "Inbound email appended as a reply to the existing ticket.";
                TempData["MsgType"] = "success";
                return RedirectToAction("TicketDetail", new { id = replyTicket.Pid });
            }

            var ticket = new Ticket
            {
                Title = form.Subject,
                Description = form.Body,
                Category = CategoryType.Other,
                Priority = ThreatLevel.Medium,
                Impact = ImpactLevel.Medium,
                Urgency = UrgencyLevel.Medium,
                Location = string.Empty,
                SubmittedById = senderId,
                SubmittedAt = DateTime.UtcNow,
                LastUpdatedAt = DateTime.UtcNow
            };

            var created = await _tickets.CreateAsync(ticket, ct);
            var assignedHelpdesk = await AssignBestHelpdeskAsync(ct, ticket.Category.ToString(), ticket.Priority.ToString());
            if (assignedHelpdesk is not null)
                await _tickets.AssignWithHistoryAsync(created.Pid, assignedHelpdesk, user.UserId, ct);

            if (form.Attachment is { Length: > 0 } file && !await SaveAttachmentAsync(created.Pid, user.UserId, file, ct))
            {
                TempData["Message"] = "Ticket created, but the attachment was not saved.";
                TempData["MsgType"] = "warning";
            }

            var updated = await _tickets.GetByIdAsync(created.Pid, ct);
            if (updated is not null)
                await NotifyTicketChangedAsync(updated, TicketStatus.Open, null, "Inbound email received.", user.UserId, ct);

            TempData["Message"] = "Inbound email created a ticket.";
            TempData["MsgType"] = "success";
            return RedirectToAction("TicketDetail", new { id = created.Pid });
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateTicketStatus(StatusTransitionForm form, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();

            var ticket = await _tickets.GetByIdAsync(form.TicketId, ct);
            if (ticket is null) return NotFound();
            if (!CanAccess(user, ticket) || !CanManage(user)) return Forbid();

            var ok = await _tickets.TransitionAsync(
                form.TicketId,
                form.ProposedStatus,
                form.ProposedSolution,
                form.Comment,
                user.UserId,
                ct,
                ticket.Category);

            if (!ok)
            {
                TempData["Message"] = "That status change is not allowed.";
                TempData["MsgType"] = "warning";
                return RedirectToAction("TicketDetail", new { id = form.TicketId });
            }

            var updated = await _tickets.GetByIdAsync(form.TicketId, ct);
            if (updated is not null)
            {
                await NotifyTicketChangedAsync(updated, form.ProposedStatus, form.ProposedSolution, form.Comment, user.UserId, ct);
                await AuditAsync("ticket", form.TicketId, "StatusUpdated", user.UserId, form.ProposedStatus.ToString(), ct);
            }

            if (form.ProposedStatus == TicketStatus.Resolved || form.ProposedStatus == TicketStatus.Closed)
            {
                await _surveys.GetOrCreateByTicketAsync(form.TicketId, ct);
            }

            TempData["Message"] = "Ticket status updated.";
            TempData["MsgType"] = "success";
            return RedirectToAction("TicketDetail", "Ticket", new { id = form.TicketId }, "#history");
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateTriage(TriageForm form, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();

            var ticket = await _tickets.GetByIdAsync(form.TicketId, ct);
            if (ticket is null) return NotFound();
            if (!CanAccess(user, ticket) || !CanManage(user)) return Forbid();

            var updated = new Ticket
            {
                Pid = ticket.Pid,
                Category = ticket.Category,
                Impact = form.Impact,
                Urgency = form.Urgency,
                Location = form.Location ?? string.Empty,
                AssetTag = form.AssetTag,
                CiId = form.CiId,
                CustomFields = CustomFields.Parse(form.CustomFieldsText)
            };

            if (!await _tickets.UpdateTriageAsync(updated, user.UserId, ct))
            {
                TempData["Message"] = "Triage could not be updated.";
                TempData["MsgType"] = "warning";
                return RedirectToAction("TicketDetail", new { id = form.TicketId });
            }

            TempData["Message"] = "Triage updated.";
            TempData["MsgType"] = "success";
            return RedirectToAction("TicketDetail", new { id = form.TicketId });
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LinkTicket(LinkTicketForm form, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();

            var ticket = await _tickets.GetByIdAsync(form.TicketId, ct);
            if (ticket is null) return NotFound();
            if (!CanAccess(user, ticket) || !CanManage(user)) return Forbid();

            var target = await _tickets.GetByIdAsync(form.RelatedTicketId, ct);
            if (target is null) return NotFound();

            if (!await _tickets.LinkTicketsAsync(form.TicketId, form.RelatedTicketId, form.LinkType, user.UserId, ct))
            {
                TempData["Message"] = "That link could not be created (check the ticket IDs and link type).";
                TempData["MsgType"] = "warning";
                return RedirectToAction("TicketDetail", new { id = form.TicketId });
            }

            TempData["Message"] = "Ticket linked.";
            TempData["MsgType"] = "success";
            return RedirectToAction("TicketDetail", new { id = form.TicketId });
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MergeDuplicate(MergeTicketForm form, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();

            var source = await _tickets.GetByIdAsync(form.TicketId, ct);
            if (source is null) return NotFound();
            if (!CanAccess(user, source) || !CanManage(user)) return Forbid();

            var target = await _tickets.GetByIdAsync(form.TargetTicketId, ct);
            if (target is null) return NotFound();
            if (!CanAccess(user, target)) return Forbid();

            if (!await _tickets.MergeDuplicateAsync(form.TicketId, form.TargetTicketId, user.UserId, form.Comment, ct))
            {
                TempData["Message"] = "That ticket cannot be merged into the target (check IDs or whether it is already merged).";
                TempData["MsgType"] = "warning";
                return RedirectToAction("TicketDetail", new { id = form.TicketId });
            }

            TempData["Message"] = $"Ticket #{form.TicketId} merged into #{form.TargetTicketId}.";
            TempData["MsgType"] = "success";
            return RedirectToAction("TicketDetail", new { id = form.TargetTicketId });
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignHelpdesk(AssignHelpdeskForm form, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();

            var ticket = await _tickets.GetByIdAsync(form.TicketId, ct);
            if (ticket is null) return NotFound();
            if (!CanAccess(user, ticket) || !CanManage(user)) return Forbid();

            if (string.IsNullOrWhiteSpace(form.SelectedHelpdeskId))
            {
                TempData["Message"] = "Select a helpdesk.";
                TempData["MsgType"] = "warning";
                return RedirectToAction("TicketDetail", new { id = form.TicketId });
            }

            var ok = string.IsNullOrEmpty(ticket.AssignedHelpdeskId)
                ? await _tickets.AssignWithHistoryAsync(form.TicketId, form.SelectedHelpdeskId, user.UserId, ct)
                : await _tickets.ReassignWithHistoryAsync(form.TicketId, form.SelectedHelpdeskId, user.UserId, ct);
            if (!ok)
            {
                TempData["Message"] = "The ticket cannot be assigned or reassigned in its current state.";
                TempData["MsgType"] = "warning";
                return RedirectToAction("TicketDetail", new { id = form.TicketId });
            }

            var updated = await _tickets.GetByIdAsync(form.TicketId, ct);
            if (updated is not null)
                await NotifyTicketChangedAsync(updated, updated.Status, null, $"Assigned to {form.SelectedHelpdeskId}.", user.UserId, ct);

            TempData["Message"] = string.IsNullOrEmpty(ticket.AssignedHelpdeskId) ? "Ticket assigned." : "Ticket reassigned.";
            TempData["MsgType"] = "success";
            return RedirectToAction("TicketDetail", new { id = form.TicketId });
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnassignHelpdesk(UnassignHelpdeskForm form, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();

            var ticket = await _tickets.GetByIdAsync(form.TicketId, ct);
            if (ticket is null) return NotFound();
            if (!CanAccess(user, ticket) || !CanManage(user)) return Forbid();

            if (!await _tickets.UnassignWithHistoryAsync(form.TicketId, user.UserId, ct))
            {
                TempData["Message"] = "The ticket cannot be unassigned in its current state.";
                TempData["MsgType"] = "warning";
                return RedirectToAction("TicketDetail", new { id = form.TicketId });
            }

            var updated = await _tickets.GetByIdAsync(form.TicketId, ct);
            if (updated is not null)
                await NotifyTicketChangedAsync(updated, updated.Status, null, "Ticket unassigned.", user.UserId, ct);

            TempData["Message"] = "Ticket unassigned.";
            TempData["MsgType"] = "success";
            return RedirectToAction("TicketDetail", new { id = form.TicketId });
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkTickets(BulkTicketForm form, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();
            if (!CanManage(user)) return Forbid();

            if (form.Ids is null || form.Ids.Length == 0)
            {
                TempData["Message"] = "Select at least one ticket.";
                TempData["MsgType"] = "warning";
                return RedirectToAction("TicketIndex", new
                {
                    status = form.Status,
                    search = form.Search,
                    priority = form.Priority,
                    category = form.Category,
                    assignedTo = form.AssignedTo,
                    savedViewId = form.SavedViewId
                });
            }

            var action = (form.Action ?? string.Empty).Trim().ToLowerInvariant();
            var reassigned = 0;
            var unassigned = 0;
            var statusChanged = 0;
            var skipped = 0;

            foreach (var id in form.Ids.Distinct())
            {
                var ticket = await _tickets.GetByIdAsync(id, ct);
                if (ticket is null || !CanAccess(user, ticket))
                {
                    skipped++;
                    continue;
                }

                if (action == "reassign")
                {
                    if (string.IsNullOrWhiteSpace(form.SelectedHelpdeskId))
                    {
                        skipped++;
                        continue;
                    }

                    var ok = string.IsNullOrEmpty(ticket.AssignedHelpdeskId)
                        ? await _tickets.AssignWithHistoryAsync(id, form.SelectedHelpdeskId, user.UserId, ct)
                        : await _tickets.ReassignWithHistoryAsync(id, form.SelectedHelpdeskId, user.UserId, ct);
                    if (ok)
                    {
                        var updated = await _tickets.GetByIdAsync(id, ct);
                        if (updated is not null)
                            await NotifyTicketChangedAsync(updated, updated.Status, null, $"Bulk reassigned to {form.SelectedHelpdeskId}.", user.UserId, ct);
                        reassigned++;
                    }
                    else skipped++;
                }
                else if (action == "unassign")
                {
                    if (await _tickets.UnassignWithHistoryAsync(id, user.UserId, ct))
                    {
                        var updated = await _tickets.GetByIdAsync(id, ct);
                        if (updated is not null)
                            await NotifyTicketChangedAsync(updated, updated.Status, null, "Ticket unassigned in bulk.", user.UserId, ct);
                        unassigned++;
                    }
                    else skipped++;
                }
                else if (action == "status")
                {
                    if (!Enum.TryParse<TicketStatus>(form.ProposedStatus, ignoreCase: true, out var newStatus))
                    {
                        skipped++;
                        continue;
                    }

                    if (await _tickets.TransitionAsync(id, newStatus, null, $"Bulk status update to {newStatus}.", user.UserId, ct, ticket.Category))
                    {
                        var updated = await _tickets.GetByIdAsync(id, ct);
                        if (updated is not null)
                            await NotifyTicketChangedAsync(updated, newStatus, null, "Bulk status update.", user.UserId, ct);
                        statusChanged++;
                    }
                    else skipped++;
                }
                else skipped++;
            }

            TempData["Message"] = $"Bulk update: {reassigned} reassigned, {unassigned} unassigned, {statusChanged} status changed, {skipped} skipped.";
            TempData["MsgType"] = skipped == 0 ? "success" : "warning";
            return RedirectToAction("TicketIndex", new
            {
                status = form.Status,
                search = form.Search,
                priority = form.Priority,
                category = form.Category,
                assignedTo = form.AssignedTo,
                savedViewId = form.SavedViewId
            });
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(TicketCommentForm form, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();

            var ticket = await _tickets.GetByIdAsync(form.TicketId ?? 0, ct);
            if (ticket is null) return NotFound();
            if (!CanAccess(user, ticket)) return Forbid();

            if (string.IsNullOrWhiteSpace(form.Body))
            {
                TempData["Message"] = "Comment cannot be empty.";
                TempData["MsgType"] = "warning";
                return RedirectToAction("TicketDetail", new { id = form.TicketId });
            }

            var isStaff = CanManage(user);
            var comment = new TicketComment
            {
                TicketId = ticket.Pid,
                AuthorId = user.UserId,
                AuthorName = user.Email,
                AuthorRole = user.UserRole,
                Body = form.Body.Trim(),
                PostedAt = DateTime.UtcNow,
                IsInternal = isStaff && form.IsInternal,
                MessageId = form.MessageId,
                InReplyTo = form.InReplyTo
            };

            if (!await _comments.CreateAsync(comment, ct))
            {
                TempData["Message"] = "Comment could not be saved.";
                TempData["MsgType"] = "danger";
                return RedirectToAction("TicketDetail", new { id = form.TicketId });
            }

            await AuditAsync("ticket", ticket.Pid, "CommentAdded", user.UserId, (form.IsInternal ? "Internal: " : "") + form.Body.Trim(), ct);

            if (isStaff && !form.IsInternal)
                await _tickets.RecordFirstResponseAsync(ticket.Pid, DateTime.UtcNow, ct);

            await _tickets.TouchAsync(ticket.Pid, ct);
            await NotifyCommentAsync(ticket, comment, user.UserId, ct);

            TempData["Message"] = "Comment added.";
            TempData["MsgType"] = "success";
            return RedirectToAction("TicketDetail", "Ticket", new { id = ticket.Pid }, "#comments");
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadAttachment(int ticketId, IFormFile? file, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();

            var ticket = await _tickets.GetByIdAsync(ticketId, ct);
            if (ticket is null) return NotFound();
            if (!CanAccess(user, ticket)) return Forbid();

            if (file is null || file.Length == 0)
            {
                TempData["Message"] = "Choose a file to upload.";
                TempData["MsgType"] = "warning";
                return RedirectToAction("TicketDetail", new { id = ticketId });
            }

            if (!await SaveAttachmentAsync(ticket.Pid, user.UserId, file, ct))
                return RedirectToAction("TicketDetail", "Ticket", new { id = ticketId }, "#attachments");

            TempData["Message"] = "Attachment uploaded.";
            TempData["MsgType"] = "success";
            return RedirectToAction("TicketDetail", "Ticket", new { id = ticketId }, "#attachments");
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> DownloadAttachment(int id, CancellationToken ct)
        {
            var user = await GetCurrentUserAsync(ct);
            if (user is null) return Challenge();

            var attachment = await _attachments.GetByIdAsync(id, ct);
            if (attachment is null) return NotFound();

            var ticket = await _tickets.GetByIdAsync(attachment.TicketId, ct);
            if (ticket is null) return NotFound();
            if (!CanAccess(user, ticket)) return Forbid();

            var root = Path.GetFullPath(Path.Combine(_env.ContentRootPath, "TicketAttachments"));
            var path = Path.GetFullPath(Path.Combine(root, Path.GetFileName(attachment.StoredFileName)));
            if (!path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal) || !System.IO.File.Exists(path))
                return NotFound();

            return PhysicalFile(path, attachment.ContentType, attachment.FileName);
        }

        private async Task<ApplicationUser?> GetCurrentUserAsync(CancellationToken ct)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return string.IsNullOrEmpty(userId) ? null : await _users.GetByUserIdAsync(userId, ct);
        }

        private static bool CanAccess(ApplicationUser user, Ticket ticket) =>
            user.UserRole is AppRole.Admin or AppRole.Helpdesk ||
            ticket.SubmittedById == user.UserId ||
            ticket.AssignedHelpdeskId == user.UserId;

        private static bool CanManage(ApplicationUser user) =>
            user.UserRole is AppRole.Admin or AppRole.Helpdesk;

        private static TicketStatus? ParseStatus(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return Enum.TryParse<TicketStatus>(value, ignoreCase: true, out var status) ? status : null;
        }

        private static T? ParseEnum<T>(string? value) where T : struct, Enum
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return Enum.TryParse<T>(value, ignoreCase: true, out var result) ? result : null;
        }

        private static string? NormalizeAssignedTo(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return value == "__unassigned__" ? "__unassigned__" : value;
        }

        private async Task<string?> AssignBestHelpdeskAsync(
            CancellationToken ct,
            string? category = null,
            string? priority = null)
        {
            var available = await _users.GetAvailableHelpdeskAsync(Array.Empty<string>(), ct);
            var onLeave = (await _leave.GetActiveLeaveIdsAsync(ct)).ToHashSet(StringComparer.Ordinal);
            var loads = await _tickets.GetHelpdeskLoadAsync(ct);

            var candidates = available
                .Where(helpdesk => !onLeave.Contains(helpdesk.UserId))
                .Select(helpdesk => new HelpdeskCandidate
                {
                    UserId = helpdesk.UserId,
                    DisplayName = helpdesk.Email,
                    OpenTicketCount = loads.GetValueOrDefault(helpdesk.UserId),
                    IsAvailable = helpdesk.IsAvailable,
                    IsOnLeave = false
                })
                .ToList();

            var rules = await _tickets.GetRoutingRulesAsync(ct);
            return _assignment.SelectHelpdesk(candidates, rules, category, priority);
        }

        private static readonly HashSet<string> AllowedAttachments = new(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".pdf", ".doc", ".docx",
            ".xls", ".xlsx", ".ppt", ".pptx", ".txt", ".csv", ".zip"
        };

        private async Task<bool> SaveAttachmentAsync(int ticketId, string userId, IFormFile file, CancellationToken ct)
        {
            if (file.Length > 10 * 1024 * 1024)
            {
                TempData["Message"] = "Attachments must be 10 MB or smaller.";
                TempData["MsgType"] = "warning";
                return false;
            }

            if (!_uploads.IsAllowed(file, out var uploadReason))
            {
                TempData["Message"] = uploadReason;
                TempData["MsgType"] = "warning";
                return false;
            }

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedAttachments.Contains(extension))
            {
                TempData["Message"] = "That file type is not allowed.";
                TempData["MsgType"] = "warning";
                return false;
            }

            var directory = Path.Combine(_env.ContentRootPath, "TicketAttachments");
            Directory.CreateDirectory(directory);
            var storedFileName = $"{Guid.NewGuid():N}{extension}";
            var path = Path.Combine(directory, storedFileName);

            try
            {
                await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                await file.CopyToAsync(stream, ct);
            }
            catch
            {
                try { System.IO.File.Delete(path); } catch { }
                return false;
            }

            var attachment = new TicketAttachment
            {
                TicketId = ticketId,
                FileName = Path.GetFileName(file.FileName),
                StoredFileName = storedFileName,
                ContentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
                SizeBytes = file.Length,
                UploadedById = userId,
                UploadedAt = DateTime.UtcNow
            };

            if (!await _attachments.CreateAsync(attachment, ct))
            {
                try { System.IO.File.Delete(path); } catch { }
                return false;
            }

            var ticket = await _tickets.GetByIdAsync(ticketId, ct);
            if (ticket is not null)
            {
                await _tickets.TouchAsync(ticketId, ct);
                await _history.CreateAsync(new TicketHistoryEntry
                {
                    TicketId = ticket.Pid,
                    ChangedById = userId,
                    FromStatus = ticket.Status,
                    ToStatus = ticket.Status,
                    Notes = "Attachment added.",
                    Solution = null,
                    ChangedAt = DateTime.UtcNow
                }, ct);
            }

            return true;
        }

        private async Task NotifyCommentAsync(Ticket ticket, TicketComment comment, string authorId, CancellationToken ct)
        {
            var recipientId = comment.IsInternal ? ticket.SubmittedById : ticket.AssignedHelpdeskId;
            if (string.IsNullOrEmpty(recipientId) || recipientId == authorId) return;

            var notification = new Notification
            {
                Type = NotificationType.TicketUpdate,
                Title = $"New comment on ticket #{ticket.Pid}",
                Body = $"{comment.AuthorName} posted a {(comment.IsInternal ? "internal" : "public")} comment: {comment.Body}",
                RelatedTicketId = ticket.Pid,
                PinPriority = 0,
                IsActive = true,
                CreatedById = authorId
            };

            await _notifications.CreateForUserAsync(notification, recipientId, ct);

            var recipient = await _users.GetByUserIdAsync(recipientId, ct);
            if (recipient is null) return;

            try
            {
                await _email.SendAsync(
                    recipient.Email,
                    $"New comment on ticket #{ticket.Pid}",
                    $"<p>{System.Net.WebUtility.HtmlEncode(comment.AuthorName)} posted a comment:</p><p>{System.Net.WebUtility.HtmlEncode(comment.Body)}</p>",
                    $"{comment.AuthorName} posted a comment: {comment.Body}",
                    ct);
            }
            catch
            {
                // Email is best-effort; the in-app notification remains the source of truth.
            }
        }

        private async Task NotifyTicketChangedAsync(
            Ticket ticket,
            TicketStatus newStatus,
            string? solution,
            string? comment,
            string changedById,
            CancellationToken ct)
        {
            var recipients = new List<string> { ticket.SubmittedById };
            if (!string.IsNullOrEmpty(ticket.AssignedHelpdeskId))
                recipients.Add(ticket.AssignedHelpdeskId);

            var notification = new Notification
            {
                Type = NotificationType.TicketUpdate,
                Title = $"Ticket #{ticket.Pid} is {newStatus}",
                Body = string.IsNullOrWhiteSpace(comment)
                    ? $"Ticket #{ticket.Pid} has been updated to {newStatus}."
                    : $"Ticket #{ticket.Pid} has been updated to {newStatus}: {comment}",
                RelatedTicketId = ticket.Pid,
                PinPriority = 0,
                IsActive = true,
                CreatedById = changedById
            };

            foreach (var recipient in recipients.Where(id => id != changedById).Distinct(StringComparer.Ordinal))
                await _notifications.CreateForUserAsync(notification, recipient, ct);

            var submitter = await _users.GetByUserIdAsync(ticket.SubmittedById, ct);
            if (submitter is not null)
            {
                try
                {
                    await _email.NotifyTicketUpdateAsync(
                        submitter.Email,
                        submitter.Email,
                        ticket.Pid,
                        ticket.Title,
                        newStatus,
                        solution,
                        comment,
                        ct);
                }
                catch
                {
                    // Email is best-effort.
                }
            }

            if (!string.IsNullOrEmpty(ticket.AssignedHelpdeskId) && ticket.AssignedHelpdeskId != ticket.SubmittedById)
            {
                var assignee = await _users.GetByUserIdAsync(ticket.AssignedHelpdeskId, ct);
                if (assignee is not null)
                {
                    try
                    {
                        await _email.NotifyTicketUpdateAsync(
                            assignee.Email,
                            assignee.Email,
                            ticket.Pid,
                            ticket.Title,
                            newStatus,
                            solution,
                            comment,
                            ct);
                    }
                    catch
                    {
                        // Email is best-effort.
                    }
                }
            }
        }

        #endregion
    }
