namespace C300.Models;

/// <summary>
/// Routing preference used when a new ticket is created. A blank priority
/// means the rule applies to every priority for that category.
/// </summary>
public class RoutingRule
{
    public int Pid { get; set; }
    public string Category { get; set; } = string.Empty;
    public string? Priority { get; set; }
    public string HelpdeskId { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}