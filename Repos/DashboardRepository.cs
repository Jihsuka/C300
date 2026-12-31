using C300.Models;
using C300.Repos;
using C300.Submissions;
using C300.Utils;

namespace C300.Repos;

public class DashboardRepository
{
    private readonly TicketRepository _tickets;

    public DashboardRepository(TicketRepository tickets)
    {
        _tickets = tickets;
    }

    public async Task<DashboardStats> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        var startOfToday = DateTime.UtcNow.Date;
        var stats = new DashboardStats();

        var row = await Db.QueryFirstOrDefaultAsync<dynamic>(
            @"SELECT
                COUNT(*) FILTER (WHERE STATUS IN ('Submitted', 'Open', 'Pending'))::int AS OpenTickets,
                COUNT(*) FILTER (WHERE STATUS = 'Pending')::int AS PendingTickets,
                COUNT(*) FILTER (WHERE STATUS = 'Resolved' AND RESOLVEDAT >= @Start)::int AS ResolvedToday,
                COUNT(*) FILTER (WHERE STATUS = 'Closed' AND CLOSEDAT >= @Start)::int AS ClosedToday,
                (SELECT COUNT(*) FROM ITuser WHERE IsAvailable)::int AS TotalActiveUsers,
                (SELECT COUNT(*)
                 FROM ITuser U
                 WHERE U.UserRole = 'helpdesk' AND U.IsAvailable
                   AND NOT EXISTS (
                       SELECT 1 FROM Leave L
                       WHERE L.SubmittedById = U.UserId
                         AND L.Status = 'Approved'
                         AND L.LeaveStartDate <= NOW()
                         AND L.LeaveEndDate >= NOW()
                   ))::int AS AvailableHelpdesk,
                COUNT(*) FILTER (WHERE (ASSIGNEDTO IS NULL OR ASSIGNEDTO = '')
                    AND STATUS IN ('Submitted', 'Open', 'Pending'))::int AS UnassignedTickets,
                COUNT(*)::int AS TotalTicketsAllTime,
                COALESCE(AVG(EXTRACT(EPOCH FROM (RESOLVEDAT - SUBMITTEDAT)) / 3600.0), 0)::float8 AS AvgResolutionTimeHours,
                COUNT(*) FILTER (WHERE PRIORITY = 'Critical'
                    AND STATUS IN ('Submitted', 'Open', 'Pending'))::int AS CriticalOpen
              FROM Ticket",
            new { Start = startOfToday },
            cancellationToken);

        if (row is not null)
        {
            stats.OpenTickets = Convert.ToInt32(row.opentickets ?? 0);
            stats.PendingTickets = Convert.ToInt32(row.pendingtickets ?? 0);
            stats.ResolvedToday = Convert.ToInt32(row.resolvedtoday ?? 0);
            stats.ClosedToday = Convert.ToInt32(row.closedtoday ?? 0);
            stats.TotalActiveUsers = Convert.ToInt32(row.totalactiveusers ?? 0);
            stats.AvailableHelpdesk = Convert.ToInt32(row.availablehelpdesk ?? 0);
            stats.UnassignedTickets = Convert.ToInt32(row.unassignedtickets ?? 0);
            stats.TotalTicketsAllTime = Convert.ToInt32(row.totalticketsalltime ?? 0);
            stats.AvgResolutionTimeHours = Convert.ToDouble(row.avgresolutiontimehours ?? 0);
            stats.CriticalOpen = Convert.ToInt32(row.criticalopen ?? 0);
        }

        stats.ByPriority = await GroupCountsAsync<ThreatLevel>(
            "SELECT PRIORITY AS Label, COUNT(*) AS Value FROM Ticket GROUP BY PRIORITY",
            label => Enum.Parse<ThreatLevel>(label, ignoreCase: true),
            cancellationToken);
        stats.ByStatus = await GroupCountsAsync<TicketStatus>(
            "SELECT STATUS AS Label, COUNT(*) AS Value FROM Ticket GROUP BY STATUS",
            label => Enum.Parse<TicketStatus>(label, ignoreCase: true),
            cancellationToken);
        stats.ByCategory = await GroupCountsAsync<string>(
            "SELECT CATEGORY AS Label, COUNT(*) AS Value FROM Ticket GROUP BY CATEGORY",
            label => label,
            cancellationToken);

        var recent = await Db.QueryAsync<dynamic>(
            @"SELECT SUBMITTEDAT::date AS Date, COUNT(*) AS Value
              FROM Ticket
              WHERE SUBMITTEDAT >= NOW() - INTERVAL '14 days'
              GROUP BY SUBMITTEDAT::date
              ORDER BY Date",
            cancellationToken: cancellationToken);

        var counts = new Dictionary<DateTime, int>();
        foreach (var recentRow in recent)
        {
            var date = DateTime.SpecifyKind(Convert.ToDateTime(recentRow.date), DateTimeKind.Utc).Date;
            counts[date] = Convert.ToInt32(recentRow.value);
        }

        stats.Last14DaysTicketCounts = Enumerable.Range(0, 14)
            .Select(offset =>
            {
                var date = DateTime.UtcNow.Date.AddDays(-13 + offset);
                return (date, counts.TryGetValue(date, out var value) ? value : 0);
            })
            .ToList();

        return stats;
    }

    public async Task<HelpdeskDashboard> GetHelpdeskStatsAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var data = new HelpdeskDashboard
        {
            IsOnLeave = await Db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (
                    SELECT 1 FROM Leave
                    WHERE SubmittedById = @UserId
                      AND Status = 'Approved'
                      AND LeaveStartDate <= NOW()
                      AND LeaveEndDate >= NOW()
                  )",
                new { UserId = userId },
                cancellationToken)
        };

        data.AssignedOpen = await Db.ExecuteScalarAsync<int>(
            @"SELECT COUNT(*) FROM Ticket
              WHERE ASSIGNEDTO = @UserId
                AND STATUS IN ('Submitted', 'Open', 'Pending')",
            new { UserId = userId },
            cancellationToken);

        data.AssignedPending = await Db.ExecuteScalarAsync<int>(
            @"SELECT COUNT(*) FROM Ticket
              WHERE ASSIGNEDTO = @UserId AND STATUS = 'Pending'",
            new { UserId = userId },
            cancellationToken);

        data.ResolvedByMeThisWeek = await Db.ExecuteScalarAsync<int>(
            @"SELECT COUNT(*) FROM Ticket
              WHERE ASSIGNEDTO = @UserId AND STATUS = 'Resolved' AND RESOLVEDAT >= NOW() - INTERVAL '7 days'",
            new { UserId = userId },
            cancellationToken);

        data.ClosedByMeThisWeek = await Db.ExecuteScalarAsync<int>(
            @"SELECT COUNT(*) FROM Ticket
              WHERE ASSIGNEDTO = @UserId AND STATUS = 'Closed' AND CLOSEDAT >= NOW() - INTERVAL '7 days'",
            new { UserId = userId },
            cancellationToken);

        data.UnreadNotifications = await Db.ExecuteScalarAsync<int>(
            @"SELECT COUNT(*)
              FROM UserNotification UN
              JOIN Notification N ON N.Pid = UN.NotificationId
              WHERE UN.UserId = @UserId AND UN.Status = 'Unread'
                AND N.IsActive
                AND (N.ExpiresAt IS NULL OR N.ExpiresAt > NOW())",
            new { UserId = userId },
            cancellationToken);

        var all = await _tickets.GetForUserAsync(
            userId, isHelpdesk: true, isAdmin: false, page: 1, pageSize: 200, cancellationToken: cancellationToken);

        data.AssignedTickets = all
            .Where(ticket => string.Equals(ticket.AssignedHelpdeskId, userId, StringComparison.Ordinal))
            .Where(ticket => ticket.Status is "Submitted" or "Open" or "Pending")
            .Take(20)
            .ToList();

        return data;
    }

    public async Task<UserDashboard> GetUserStatsAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var data = new UserDashboard
        {
            MyOpenTickets = await Db.ExecuteScalarAsync<int>(
                @"SELECT COUNT(*) FROM Ticket
                  WHERE SUBMITTEDBYID = @UserId
                    AND STATUS IN ('Submitted', 'Open', 'Pending')",
                new { UserId = userId },
                cancellationToken),
            MyPendingTickets = await Db.ExecuteScalarAsync<int>(
                @"SELECT COUNT(*) FROM Ticket
                  WHERE SUBMITTEDBYID = @UserId AND STATUS = 'Pending'",
                new { UserId = userId },
                cancellationToken),
            MyResolvedThisMonth = await Db.ExecuteScalarAsync<int>(
                @"SELECT COUNT(*) FROM Ticket
                  WHERE SUBMITTEDBYID = @UserId
                    AND STATUS = 'Resolved'
                    AND RESOLVEDAT >= DATE_TRUNC('month', NOW())",
                new { UserId = userId },
                cancellationToken)
        };

        data.RecentTickets = await _tickets.GetForUserAsync(
            userId, isHelpdesk: false, isAdmin: false, page: 1, pageSize: 10, cancellationToken: cancellationToken);

        return data;
    }

    private async Task<Dictionary<TKey, int>> GroupCountsAsync<TKey>(
        string sql,
        Func<string, TKey> parse,
        CancellationToken cancellationToken)
    {
        var rows = await Db.QueryAsync<dynamic>(sql, cancellationToken: cancellationToken);
        var result = new Dictionary<TKey, int>();

        foreach (var row in rows)
        {
            var label = Convert.ToString(row.label) ?? string.Empty;
            result[parse(label)] = Convert.ToInt32(row.value);
        }

        return result;
    }
}