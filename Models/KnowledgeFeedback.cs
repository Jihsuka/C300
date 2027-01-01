namespace C300.Models;

public class KnowledgeFeedback
{
    public int Pid { get; set; }
    public int ArticleId { get; set; }
    public int? TicketId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class KnowledgeFeedbackForm
{
    public int ArticleId { get; set; }
    public int? TicketId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
}

public class KnowledgeSearchTrend
{
    public string Query { get; set; } = string.Empty;
    public int Count { get; set; }
}