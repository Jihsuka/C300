namespace C300.Models;

public class CsatSurvey
{
    public int Pid { get; set; }
    public int TicketId { get; set; }
    public string Token { get; set; } = string.Empty;
    public int? Score { get; set; }
    public string? Comment { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? SentAt { get; set; }
    public bool? WasResolved { get; set; }
}
