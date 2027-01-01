using C300.Models;

namespace C300.Models;

public class KnowledgeIndexViewModel
{
    public List<KnowledgeArticle> Articles { get; set; } = new();
    public string? Search { get; set; }
    public string? Category { get; set; }
    public bool CanManage { get; set; }
    public List<KnowledgeSearchTrend> TopSearches { get; set; } = new();
    public List<KnowledgeSearchTrend> NoResultSearches { get; set; } = new();
}
