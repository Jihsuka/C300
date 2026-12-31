namespace C300.Models;

public class TicketIndexViewModel
{
    public List<TicketResult> Tickets { get; set; } = new();
    public List<SavedView> SavedViews { get; set; } = new();
    public List<HelpdeskCandidate> AvailableHelpdesks { get; set; } = new();
    public bool CanManage { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
    public string? Priority { get; set; }
    public string? Category { get; set; }
    public string? AssignedTo { get; set; }
    public int? SavedViewId { get; set; }
}