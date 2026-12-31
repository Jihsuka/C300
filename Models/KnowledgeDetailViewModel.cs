using C300.Models;

namespace C300.Models;

public class KnowledgeDetailViewModel
{
    public KnowledgeArticle Article { get; set; } = new();
    public List<TicketKnowledgeLink> LinkedTickets { get; set; } = new();
    public bool CanManage { get; set; }
}
