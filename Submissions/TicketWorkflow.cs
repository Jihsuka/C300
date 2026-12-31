using C300.Models;

namespace C300.Submissions;

/// <summary>
/// Ticket lifecycle rules shared by controllers and tests. The standard matrix is
/// used by Other categories; ServiceRequest and AccountAccess have explicit intake
/// and closure rules.
/// </summary>
public static class TicketWorkflow
{
    public static bool IsAllowed(TicketStatus from, TicketStatus to)
    {
        if (from == to) return false;

        return (from, to) switch
        {
            (TicketStatus.Submitted, TicketStatus.Open) => true,
            (TicketStatus.Open, TicketStatus.Pending) => true,
            (TicketStatus.Open, TicketStatus.Resolved) => true,
            (TicketStatus.Pending, TicketStatus.Open) => true,
            (TicketStatus.Pending, TicketStatus.Resolved) => true,
            (TicketStatus.Resolved, TicketStatus.Open) => true,
            (TicketStatus.Resolved, TicketStatus.Closed) => true,
            (TicketStatus.Closed, TicketStatus.Open) => true,
            _ => false
        };
    }

    public static bool IsAllowed(CategoryType category, TicketStatus from, TicketStatus to)
    {
        if (category == CategoryType.ServiceRequest)
        {
            return (from, to) switch
            {
                (TicketStatus.Submitted, TicketStatus.Open) => true,
                (TicketStatus.Submitted, TicketStatus.Pending) => true,
                (TicketStatus.Open, TicketStatus.Resolved) => true,
                (TicketStatus.Pending, TicketStatus.Resolved) => true,
                (TicketStatus.Resolved, TicketStatus.Closed) => true,
                (TicketStatus.Resolved, TicketStatus.Open) => true,
                _ => false
            };
        }

        if (category == CategoryType.AccountAccess)
        {
            return (from, to) switch
            {
                (TicketStatus.Submitted, TicketStatus.Open) => true,
                (TicketStatus.Open, TicketStatus.Pending) => true,
                (TicketStatus.Open, TicketStatus.Resolved) => true,
                (TicketStatus.Pending, TicketStatus.Open) => true,
                (TicketStatus.Pending, TicketStatus.Resolved) => true,
                (TicketStatus.Resolved, TicketStatus.Open) => true,
                (TicketStatus.Resolved, TicketStatus.Closed) => true,
                _ => false
            };
        }

        return IsAllowed(from, to);
    }

    public static IEnumerable<TicketStatus> GetAllowedStatuses(CategoryType category, TicketStatus from)
        => Enum.GetValues<TicketStatus>().Where(status => IsAllowed(category, from, status));

    public static (DateTime? ResolvedAt, DateTime? ClosedAt) ApplyTimestamps(
        TicketStatus from,
        TicketStatus to,
        DateTime now,
        DateTime? currentResolvedAt = null,
        DateTime? currentClosedAt = null)
    {
        DateTime? resolvedAt = null;
        DateTime? closedAt = null;

        if (to == TicketStatus.Resolved || to == TicketStatus.Closed)
        {
            resolvedAt = (to == TicketStatus.Resolved || from != TicketStatus.Resolved)
                ? now
                : currentResolvedAt;

            closedAt = to == TicketStatus.Closed ? now : currentClosedAt;
        }
        else if (from == TicketStatus.Resolved || from == TicketStatus.Closed)
        {
            // Reopened: clear the old closure timestamps.
            resolvedAt = null;
            closedAt = null;
        }

        return (resolvedAt, closedAt);
    }
}