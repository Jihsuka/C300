using C300.Submissions;

namespace C300.Models;

public class StatusTransitionForm
{
    public int TicketId { get; set; }
    public TicketStatus ProposedStatus { get; set; }
    public string? ProposedSolution { get; set; }
    public string? Comment { get; set; }
}
