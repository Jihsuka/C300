namespace C300.Models;

public class TicketKnowledgeLink
{
    public int Pid { get; set; }
    public int TicketId { get; set; }
    public int ArticleId { get; set; }
    public string CreatedById { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string? ArticleTitle { get; set; }
    public string? ArticleCategory { get; set; }
    public bool ArticlePublished { get; set; }
    public string? TicketTitle { get; set; }
    public string? TicketStatus { get; set; }
}
