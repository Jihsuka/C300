using C300.Submissions;

namespace C300.Utils;

/// <summary>
/// Priority-based response targets used to surface SLA due/breach state in the UI.
/// </summary>
public static class TicketSla
{
    public static TimeSpan TargetResponseTime(ThreatLevel priority) => priority switch
    {
        ThreatLevel.Critical => TimeSpan.FromHours(1),
        ThreatLevel.High => TimeSpan.FromHours(4),
        ThreatLevel.Medium => TimeSpan.FromHours(8),
        _ => TimeSpan.FromHours(24)
    };

    public static DateTime GetDueAt(DateTime submittedAt, ThreatLevel priority) =>
        submittedAt + TargetResponseTime(priority);

    public static bool IsBreached(DateTime submittedAt, ThreatLevel priority, DateTime? now = null) =>
        (now ?? DateTime.UtcNow) > GetDueAt(submittedAt, priority);
}