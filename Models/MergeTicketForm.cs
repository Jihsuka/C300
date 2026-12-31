namespace C300.Models;

public class MergeTicketForm
{
    public int TicketId { get; set; }
    public int TargetTicketId { get; set; }
    public string? Comment { get; set; }
}
