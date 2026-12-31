using C300.Models;

namespace C300.Services;

public class TicketAssignmentService
{
    public string? SelectHelpdesk(IEnumerable<HelpdeskCandidate> candidates)
    {
        if (candidates is null) return null;

        return candidates
            .Where(candidate => candidate.IsAvailable && !candidate.IsOnLeave)
            .OrderBy(candidate => candidate.OpenTicketCount)
            .ThenBy(candidate => candidate.UserId, StringComparer.Ordinal)
            .Select(candidate => candidate.UserId)
            .FirstOrDefault();
    }
}