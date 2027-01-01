using C300.Submissions;

namespace C300.Models;

public class CsatReportViewModel
{
    public int TotalSurveys { get; set; }
    public int SubmittedCount { get; set; }
    public int RatedCount { get; set; }
    public int SkippedCount { get; set; }
    public int PositiveCount { get; set; }
    public double? PositivePercentage { get; set; }
    public double? AverageScore { get; set; }
    public int PendingCount { get; set; }
    public List<RecentCsat> Recent { get; set; } = new();
}

public class RecentCsat
{
    public int TicketId { get; set; }
    public string TicketTitle { get; set; } = string.Empty;
    public int? Score { get; set; }
    public string? Comment { get; set; }
    public bool? WasResolved { get; set; }
    public DateTime? SubmittedAt { get; set; }
}

public class TicketStatusViewModel
{
    public int TicketId { get; set; }
    public TicketStatus Status { get; set; }
    public ThreatLevel Priority { get; set; }
    public CategoryType Category { get; set; }
    public DateTime SubmittedAt { get; set; }
    public DateTime LastUpdatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}