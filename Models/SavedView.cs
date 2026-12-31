namespace C300.Models;

/// <summary>
/// A per-user saved ticket-filter set.
/// </summary>
public class SavedView
{
    public int Pid { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Status { get; set; }
    public string? Priority { get; set; }
    public string? Category { get; set; }
    public string? AssignedTo { get; set; }
    public string? Search { get; set; }
}