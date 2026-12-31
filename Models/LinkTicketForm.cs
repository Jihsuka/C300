namespace C300.Models;

public class LinkTicketForm
{
    public int TicketId { get; set; }
    public int RelatedTicketId { get; set; }
    public string LinkType { get; set; } = "RelatesTo";
}
