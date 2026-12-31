using C300.Models;

namespace C300.Services;

public class TicketAssignmentService
{
    public string? SelectHelpdesk(IEnumerable<HelpdeskCandidate> candidates) =>
        SelectHelpdesk(candidates, null, null, null);

    public string? SelectHelpdesk(
        IEnumerable<HelpdeskCandidate> candidates,
        IEnumerable<RoutingRule>? rules,
        string? category,
        string? priority)
    {
        if (candidates is null) return null;

        var eligible = candidates
            .Where(candidate => candidate.IsAvailable && !candidate.IsOnLeave)
            .ToList();
        if (eligible.Count == 0) return null;

        if (rules is not null && !string.IsNullOrWhiteSpace(category))
        {
            var rule = rules.FirstOrDefault(candidate =>
                candidate.IsActive
                && string.Equals(candidate.Category, category, StringComparison.OrdinalIgnoreCase)
                && (string.IsNullOrWhiteSpace(candidate.Priority)
                    || string.Equals(candidate.Priority, priority, StringComparison.OrdinalIgnoreCase)));

            if (rule is not null)
            {
                var preferred = eligible
                    .Where(candidate => string.Equals(candidate.UserId, rule.HelpdeskId, StringComparison.Ordinal))
                    .OrderBy(candidate => candidate.OpenTicketCount)
                    .ThenBy(candidate => candidate.UserId, StringComparer.Ordinal)
                    .FirstOrDefault();

                if (preferred is not null) return preferred.UserId;
            }
        }

        return eligible
            .OrderBy(candidate => candidate.OpenTicketCount)
            .ThenBy(candidate => candidate.UserId, StringComparer.Ordinal)
            .Select(candidate => candidate.UserId)
            .FirstOrDefault();
    }
}