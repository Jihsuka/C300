namespace C300.Models;

public class SlaRefreshResult
{
    public int TicketId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? AssignedHelpdeskId { get; set; }
    public string RequesterId { get; set; } = string.Empty;
    public TicketSlaState State { get; set; }
    public bool Notify { get; set; }
}

public class SlaTicket
{
    public int TicketId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? AssignedHelpdeskId { get; set; }
    public string RequesterId { get; set; } = string.Empty;
    public TicketSlaState State { get; set; }
}
