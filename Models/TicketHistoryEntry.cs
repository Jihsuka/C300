using System.ComponentModel.DataAnnotations;
using C300.Submissions;

namespace C300.Models;

/// <summary>
/// Immutable audit record of a ticket status change.
/// </summary>
public class TicketHistoryEntry
{
    public int Pid { get; set; }
    public int TicketId { get; set; }
    public string ChangedById { get; set; } = string.Empty; // "system" for auto-assignment
    public TicketStatus? FromStatus { get; set; }
    public TicketStatus ToStatus { get; set; }
    public string? Notes { get; set; }       // optional comment
    public string? Solution { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}
