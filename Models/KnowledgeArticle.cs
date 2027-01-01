namespace C300.Models;

public class KnowledgeArticle
{
    public int Pid { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public bool IsPublished { get; set; }
    public string CreatedById { get; set; } = string.Empty;
    public string? CreatedByEmail { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? ExpiresOn { get; set; }
    public int LinkedTicketCount { get; set; }
}
