using C300.Submissions;

namespace C300.Models;

public class TicketDetailViewModel
{
    public Ticket Ticket { get; set; } = new();
    public List<TicketComment> Comments { get; set; } = new();
    public List<TicketAttachment> Attachments { get; set; } = new();
    public List<TicketHistoryEntry> History { get; set; } = new();
    public List<HelpdeskCandidate> AvailableHelpdesks { get; set; } = new();
    public IEnumerable<TicketStatus> AllowedStatuses { get; set; } = Array.Empty<TicketStatus>();
    public bool CanManage { get; set; }
    public AssignHelpdeskForm? AssignHelpdeskId_Open { get; set; }
    public AssignHelpdeskForm? AssignHelpdeskId_Close { get; set; }
    public TicketCommentForm NewComment { get; set; } = new();
    public StatusTransitionForm NewStatus { get; set; } = new();
    public TriageForm TriageForm { get; set; } = new();
    public List<TicketLink> Links { get; set; } = new();
    public List<KnowledgeArticle> Suggestions { get; set; } = new();
    public List<TicketKnowledgeLink> LinkedArticles { get; set; } = new();
    public KnowledgeLinkForm KnowledgeLinkForm { get; set; } = new();
    public List<EmailTemplate> EmailTemplates { get; set; } = new();
    public CsatSurvey? CsatSurvey { get; set; }
}
