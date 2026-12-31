namespace C300.Models;

public class HelpdeskCandidate
{
    public string UserId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public int OpenTicketCount { get; set; }
    public bool IsAvailable { get; set; } = true;
    public bool IsOnLeave { get; set; }
}