namespace C300.Models;

public class BulkTicketForm
{
    public int[] Ids { get; set; } = Array.Empty<int>();
    public string Action { get; set; } = "Reassign";
    public string SelectedHelpdeskId { get; set; } = string.Empty;
    public string ProposedStatus { get; set; } = string.Empty;

    // Current filters, so a bulk action can return the user to the same view.
    public string? Status { get; set; }
    public string? Search { get; set; }
    public string? Priority { get; set; }
    public string? Category { get; set; }
    public string? AssignedTo { get; set; }
    public int? SavedViewId { get; set; }
}