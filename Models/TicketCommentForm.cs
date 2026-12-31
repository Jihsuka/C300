using C300.Submissions;

namespace C300.Models;

/// <summary>
/// Form model for new ticket comments and internal notes.
/// </summary>
public class TicketCommentForm
{
    public int? TicketId { get; set; }
    public string? Body { get; set; }
    public string? AuthorName { get; set; }
    public bool IsInternal { get; set; } = false;
    public string? MessageId { get; set; }
    public string? InReplyTo { get; set; }
}
