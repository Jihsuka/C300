using C300.Submissions;

namespace C300.Models;

/// <summary>
/// Aggregated stats for the admin dashboard.
/// 
/// </summary>
public class DashboardStats
{
    public int OpenTickets { get; set; }
    public int PendingTickets { get; set; }
    public int ResolvedToday { get; set; }
    public int ClosedToday { get; set; }
    public int TotalActiveUsers { get; set; }
    public int AvailableHelpdesk { get; set; }
    public int UnassignedTickets { get; set; }
    public int TotalTicketsAllTime { get; set; }
    public double AvgResolutionTimeHours { get; set; }
    public int CriticalOpen { get; set; }
    public Dictionary<ThreatLevel, int> ByPriority { get; set; } = new();
    public Dictionary<TicketStatus, int> ByStatus { get; set; } = new();
    public Dictionary<string, int> ByCategory { get; set; } = new();
    public List<(DateTime Date, int Count)> Last14DaysTicketCounts { get; set; } = new();
}
