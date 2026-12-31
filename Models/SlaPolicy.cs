using C300.Submissions;

namespace C300.Models;

public class SlaPolicy
{
    public int Pid { get; set; }
    public ThreatLevel Priority { get; set; }
    public string? Category { get; set; }
    public int ResponseMinutes { get; set; }
    public int ResolutionMinutes { get; set; }
    public int? EscalateAfterResponseMinutes { get; set; }
    public bool IsActive { get; set; } = true;
}

public enum TicketSlaState
{
    OnTrack,
    AtRisk,
    Breached,
    Escalated,
    Completed
}
