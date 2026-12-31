namespace C300.Models;

/// <summary>
/// End-user dashboard summary.
/// </summary>
public class UserDashboard
{
    public int MyOpenTickets { get; set; }
    public int MyPendingTickets { get; set; }
    public int MyResolvedThisMonth { get; set; }
    public List<TicketResult> RecentTickets { get; set; } = new();
}
