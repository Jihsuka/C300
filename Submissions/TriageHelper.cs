using C300.Models;

namespace C300.Submissions;

/// <summary>
/// Advisory ITIL-style impact/urgency matrix used to suggest a priority.
/// The selected priority remains the record of the triager's decision.
/// </summary>
public static class TriageHelper
{
    public static ThreatLevel SuggestedPriority(ImpactLevel impact, UrgencyLevel urgency)
    {
        if (impact == ImpactLevel.Critical) return ThreatLevel.Critical;

        if (impact == ImpactLevel.High)
            return urgency >= UrgencyLevel.High ? ThreatLevel.Critical : ThreatLevel.High;

        if (impact == ImpactLevel.Medium)
            return urgency >= UrgencyLevel.High ? ThreatLevel.High : ThreatLevel.Medium;

        return ThreatLevel.Low;
    }
}