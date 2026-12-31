namespace C300.Models;

/// <summary>
/// Helpdesk-specific dashboard summary.
/// </summary>
public class HelpdeskDashboard
{
    public int AssignedOpen { get; set; }
    public int AssignedPending { get; set; }
    public int ResolvedByMeThisWeek { get; set; }
    public int ClosedByMeThisWeek { get; set; }
    public int UnreadNotifications { get; set; }
    public bool IsOnLeave { get; set; }
    public List<TicketResult> AssignedTickets { get; set; } = new();
}
