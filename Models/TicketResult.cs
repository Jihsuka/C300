using C300.Submissions;

namespace C300.Models;

/// <summary>
/// Lightweight ticket DTO used primarily by views that list tickets.
/// </summary>
public class TicketResult
{
    public int Pid { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Impact { get; set; } = string.Empty;
    public string Urgency { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string? AssetTag { get; set; }
    public string? CiId { get; set; }
    public int? DuplicateOfId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string SubmittedById { get; set; } = string.Empty;
    public string? SubmittedByName { get; set; }
    public string? AssignedHelpdeskId { get; set; }
    public string? AssignedHelpdeskName { get; set; }
    public DateTime SubmittedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public DateTime LastUpdatedAt { get; set; }
    public DateTime SlaDueAt { get; set; }
    public bool SlaBreached { get; set; }
    public DateTime? FirstResponseAt { get; set; }
    public DateTime? ResponseDueAt { get; set; }
    public DateTime? ResolutionDueAt { get; set; }
    public TicketSlaState SlaState { get; set; } = TicketSlaState.OnTrack;
    public DateTime? SlaEscalatedAt { get; set; }
    public string? Solution { get; set; }
}
