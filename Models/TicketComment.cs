using System.ComponentModel.DataAnnotations;
using C300.Submissions;

namespace C300.Models;

/// <summary>
/// Threaded comment on a ticket — posted by user or helpdesk.
/// </summary>
public class TicketComment
{
    public int Pid { get; set; }
    public int TicketId { get; set; }
    public string AuthorId { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public AppRole AuthorRole { get; set; }
    public string Body { get; set; } = string.Empty;
    public DateTime PostedAt { get; set; } = DateTime.UtcNow;
    public bool IsInternal { get; set; }   // true = only visible to helpdesk/admin
    public string? MessageId { get; set; }
    public string? InReplyTo { get; set; }
}
