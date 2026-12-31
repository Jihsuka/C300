namespace C300.Models;

public class TicketLink
{
    public int Pid { get; set; }
    public int TicketId { get; set; }
    public int RelatedTicketId { get; set; }
    public string LinkType { get; set; } = string.Empty;
    public string CreatedById { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string? RelatedTitle { get; set; }
    public string? RelatedStatus { get; set; }
}
