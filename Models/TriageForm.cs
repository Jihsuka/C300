using C300.Submissions;

namespace C300.Models;

public class TriageForm
{
    public int TicketId { get; set; }
    public ImpactLevel Impact { get; set; } = ImpactLevel.Medium;
    public UrgencyLevel Urgency { get; set; } = UrgencyLevel.Medium;
    public string? Location { get; set; }
    public string? AssetTag { get; set; }
    public string? CiId { get; set; }
    public string? CustomFieldsText { get; set; }
}
