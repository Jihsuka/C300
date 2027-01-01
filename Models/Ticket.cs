using System.ComponentModel.DataAnnotations;
using C300.Submissions;

namespace C300.Models;

/// <summary>
/// The canonical ticket DTO returned by the ticket repository.
/// </summary>
public class Ticket
{
    public int Pid { get; set; }

    [Required] public string Title { get; set; } = string.Empty;
    [Required] public string Description { get; set; } = string.Empty;
    [Required] public CategoryType Category { get; set; }
    [Required] public ThreatLevel Priority { get; set; }
    public ImpactLevel Impact { get; set; } = ImpactLevel.Medium;
    public UrgencyLevel Urgency { get; set; } = UrgencyLevel.Medium;
    public string Location { get; set; } = string.Empty;
    public string? AssetTag { get; set; }
    public string? CiId { get; set; }
    public string? ShareToken { get; set; }
    public int? DuplicateOfId { get; set; }
    public List<CustomFieldValue> CustomFields { get; set; } = new();
    [Required] public TicketStatus Status { get; set; } = TicketStatus.Submitted;

    [Required] public string SubmittedById { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Assigned helpdesk UserId. Empty/unassigned if no helpdesk is available.
    /// </summary>
    public string? AssignedHelpdeskId { get; set; }

    /// <summary>
    /// Final resolution text (set by helpdesk when status changes to Resolved or Closed).
    /// </summary>
    public string? Solution { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime? ClosedAt { get; set; }

    /// <summary>
    /// Last-updated timestamp used for sorting and SLA calculations.
    /// </summary>
    public DateTime LastUpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Priority-based response deadline (UTC), derived by TicketSla.
    /// </summary>
    public DateTime SlaDueAt { get; set; }
    public bool SlaBreached { get; set; }
    public DateTime? FirstResponseAt { get; set; }
    public DateTime? ResponseDueAt { get; set; }
    public DateTime? ResolutionDueAt { get; set; }
    public TicketSlaState SlaState { get; set; } = TicketSlaState.OnTrack;
    public DateTime? SlaEscalatedAt { get; set; }

    // Extended view fields (filled by JOINs)
    public string? SubmittedByName { get; set; }
    public string? AssignedHelpdeskName { get; set; }
    public int CommentCount { get; set; }
    public int AttachmentCount { get; set; }
}
