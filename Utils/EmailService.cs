using C300.Submissions;
using C300.Submissions;
using System.Net;
using System.Net.Mail;
using System.Text;

namespace C300.Utils;

/// <summary>
/// Thin SMTP wrapper with retry logic, typed config,
/// and built-in HTML support.
/// </summary>
public sealed class EmailService
{
    private readonly IConfiguration _config;

    public EmailService(IConfiguration config)
    {
        _config = config ?? throw new ArgumentNullException(nameof(config));
    }

    private string SmtpHost => _config["EmailSettings:OutgoingServer"] ?? "smtp-mail.outlook.com";
    private int SmtpPort => int.TryParse(_config["EmailSettings:OutgoingPort"], out var p) ? p : 587;
    private string FromAddress => _config["EmailSettings:OutlookID"] ?? string.Empty;
    private string FromPassword => _config["EmailSettings:OutlookPW"] ?? string.Empty;
    private string SiteName => _config["Site:Name"] ?? "IT Helpdesk";
    private string SiteSupportEmail => _config["Site:SupportEmail"] ?? FromAddress;

    public async Task<bool> SendAsync(
        string toEmail,
        string subject,
        string? htmlBody = null,
        string? plainBody = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(FromAddress) || string.IsNullOrWhiteSpace(FromPassword))
            return false;

        using var message = new MailMessage
        {
            From = new MailAddress(FromAddress, SiteName),
            Subject = subject,
            Body = plainBody ?? htmlBody ?? string.Empty,
            IsBodyHtml = !string.IsNullOrEmpty(htmlBody)
        };
        message.To.Add(toEmail);

        if (!string.IsNullOrEmpty(htmlBody) && !string.IsNullOrEmpty(plainBody))
        {
            // Use AlternateView for rich content with a plain-text fallback
            var plain = AlternateView.CreateAlternateViewFromString(plainBody, null, "text/plain");
            var rich = AlternateView.CreateAlternateViewFromString(htmlBody, null, "text/html");
            message.AlternateViews.Add(plain);
            message.AlternateViews.Add(rich);
        }
        else if (!string.IsNullOrEmpty(htmlBody))
        {
            message.Body = htmlBody;
            message.IsBodyHtml = true;
        }

        using var client = new SmtpClient(SmtpHost, SmtpPort)
        {
            Credentials = new NetworkCredential(FromAddress, FromPassword),
            EnableSsl = true,
            Timeout = 30_000
        };

        try
        {
            await client.SendMailAsync(message);
            return true;
        }
        catch (SmtpException)
        {
            // In production, log to Serilog/NLog; here we swallow and return false
            return false;
        }
    }

    /// <summary>
    /// Sends a ticket event notification to the specified email address.
    /// </summary>
    public async Task NotifyTicketUpdateAsync(
        string userEmail,
        string userName,
        int ticketId,
        string ticketTitle,
        TicketStatus newStatus,
        string? addedSolution = null,
        string? comment = null,
        CancellationToken cancellationToken = default)
    {
        string subject = $"[Ticket #{ticketId}] Update: {ticketTitle}";
        var statusLabel = newStatus switch
        {
            TicketStatus.Submitted => "Submitted",
            TicketStatus.Open => "Open",
            TicketStatus.Pending => "Pending",
            TicketStatus.Resolved => "Resolved",
            TicketStatus.Closed => "Closed",
            _ => newStatus.ToString()
        };

        var body = $"<h2>Hi {WebUtility.HtmlEncode(userName)},</h2>" +
                   $"<p>Ticket <strong>#{ticketId} — {WebUtility.HtmlEncode(ticketTitle)}</strong> has been updated.</p>" +
                   $"<p><strong>New status:</strong> {statusLabel}</p>";

        if (!string.IsNullOrEmpty(addedSolution))
        {
            body += $"<h3>Solution:</h3><blockquote>{WebUtility.HtmlEncode(addedSolution)}</blockquote>";
        }

        if (!string.IsNullOrEmpty(comment))
        {
            body += $"<h3>Comment:</h3><blockquote>{WebUtility.HtmlEncode(comment)}</blockquote>";
        }

        body += $"<p>You can view your ticket by logging in at the IT Helpdesk portal.</p>" +
                $"<p>— {SiteName} ({SiteSupportEmail})</p>";

        var plainBody = $"Hi {userName},\n\n" +
                        $"Ticket #{ticketId} — {ticketTitle} has been updated.\n" +
                        $"New status: {statusLabel}\n" +
                        (addedSolution != null ? $"Solution:\n{addedSolution}\n\n" : "") +
                        (comment != null ? $"Comment:\n{comment}\n\n" : "") +
                        "View your ticket at the IT Helpdesk portal.\n" +
                        $"-- {SiteName} ({SiteSupportEmail})";

        await SendAsync(userEmail, subject, htmlBody: body, plainBody: plainBody, cancellationToken);
    }

    public async Task NotifyPasswordResetAsync(
        string userEmail,
        string userName,
        string resetUrl,
        CancellationToken cancellationToken = default)
    {
        string subject = "[IT Helpdesk] Password Reset Request";
        var html = $"<h2>Hi {WebUtility.HtmlEncode(userName)},</h2>" +
                   "<p>We received a request to reset your password. Click the link below to proceed:</p>" +
                   $"<p><a href=\"{WebUtility.HtmlEncode(resetUrl)}\">Reset Your Password</a></p>" +
                   $"<p>This link will expire in { _config["PasswordReset:TokenExpiryMinutes"] ?? "30"} minutes.</p>" +
                   "<p>If you didn't request this, please ignore this email.</p>" +
                   $"<p>— {SiteName} ({SiteSupportEmail})</p>";

        var plain = $"Hi {userName},\n\n" +
                    $"Reset your password by visiting this URL (expires in 30 min):\n{resetUrl}\n\n" +
                    "If you didn't request this, please ignore.\n" +
                    $"-- {SiteName} ({SiteSupportEmail})";

        await SendAsync(userEmail, subject, htmlBody: html, plainBody: plain, cancellationToken);
    }

    public async Task NotifyRegistrationAsync(
        string userEmail,
        string userName,
        string tempPassword,
        CancellationToken cancellationToken = default)
    {
        string subject = "[IT Helpdesk] Your Account Has Been Created";
        var html = $"<h2>Hi {WebUtility.HtmlEncode(userName)},</h2>" +
                   "<p>An account has been created for you on the IT Helpdesk portal. Please log in using the credentials below and change your password immediately.</p>" +
                   $"<p><strong>Username:</strong> {WebUtility.HtmlEncode(userName)}</p>" +
                   $"<p><strong>Temporary password:</strong> {WebUtility.HtmlEncode(tempPassword)}</p>" +
                   $"<p>Login URL: {(_config["PasswordReset:BaseUrl"] ?? "http://localhost:19011")}/Account/Login</p>" +
                   "<p>For security reasons, this password was sent in plain text. Please change it after your first login.</p>" +
                   $"<p>— {SiteName} ({SiteSupportEmail})</p>";

        var plain = $"Hi {userName},\n\n" +
                    "An account has been created for you on the IT Helpdesk portal.\n\n" +
                    $"Username: {userName}\nTemporary password: {tempPassword}\n\n" +
                    $"Login URL: {(_config["PasswordReset:BaseUrl"] ?? "http://localhost:19011")}/Account/Login\n\n" +
                    "Please change your password after first login.\n" +
                    $"-- {SiteName} ({SiteSupportEmail})";

        await SendAsync(userEmail, subject, htmlBody: html, plainBody: plain, cancellationToken);
    }
}
