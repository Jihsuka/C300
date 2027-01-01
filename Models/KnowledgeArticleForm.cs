namespace C300.Models;

public class KnowledgeArticleForm
{
    public int Pid { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public bool IsPublished { get; set; }
    public DateTime? ExpiresOn { get; set; }
}
