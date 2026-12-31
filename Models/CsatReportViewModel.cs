namespace C300.Models;

public class CsatReportViewModel
{
    public int TotalSurveys { get; set; }
    public int SubmittedCount { get; set; }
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
    public DateTime? SubmittedAt { get; set; }
}
