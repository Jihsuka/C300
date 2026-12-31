using C300.Models;
using C300.Submissions;
using C300.Utils;
using Dapper;
using Microsoft.Extensions.Configuration;

namespace C300.Repos;

public class TicketRepository
{
    private readonly IConfiguration _config;

    public TicketRepository(IConfiguration config)
    {
        _config = config;
    }

    public async Task<Ticket?> GetByIdAsync(int ticketId, CancellationToken cancellationToken = default)
    {
        var row = await Db.QueryFirstOrDefaultAsync<dynamic>(
            @"SELECT t.*,
                     COALESCE((SELECT COUNT(*) FROM TicketComment c WHERE c.TicketId = t.Pid), 0) AS CommentCount,
                     COALESCE((SELECT COUNT(*) FROM TicketAttachment a WHERE a.TicketId = t.Pid), 0) AS AttachmentCount
              FROM Ticket t
              WHERE t.Pid = @Id",
            new { Id = ticketId },
            cancellationToken);

        return row is null ? null : MapTicket(row);
    }

    public async Task<Ticket?> GetIncludingMetaAsync(int ticketId, CancellationToken cancellationToken = default)
    {
        var row = await Db.QueryFirstOrDefaultAsync<dynamic>(
            @"SELECT t.*,
                     U1.UserId AS SubmittedByName,
                     U2.UserId AS AssignedHelpdeskName,
                     COALESCE((SELECT COUNT(*) FROM TicketComment c WHERE c.TicketId = t.Pid), 0) AS CommentCount,
                     COALESCE((SELECT COUNT(*) FROM TicketAttachment a WHERE a.TicketId = t.Pid), 0) AS AttachmentCount
              FROM Ticket t
              LEFT JOIN ITuser U1 ON t.SUBMITTEDBYID = U1.UserId
              LEFT JOIN ITuser U2 ON t.ASSIGNEDTO = U2.UserId
              WHERE t.Pid = @Id",
            new { Id = ticketId },
            cancellationToken);

        return row is null ? null : MapTicket(row);
    }

    public async Task<List<TicketResult>> GetForUserAsync(
        string userId,
        bool isHelpdesk,
        bool isAdmin,
        TicketStatus? statusFilter = null,
        string? search = null,
        int page = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var parameters = new Dictionary<string, object?>
        {
            ["Status"] = statusFilter?.ToString(),
            ["Search"] = string.IsNullOrWhiteSpace(search) ? null : $"%{search.Trim()}%",
            ["UserId"] = userId,
            ["IsHelpdesk"] = isHelpdesk,
            ["IsAdmin"] = isAdmin,
            ["PageSize"] = pageSize,
            ["Offset"] = (page - 1) * pageSize
        };

        var rows = await Db.QueryAsync<dynamic>(
            @"SELECT t.Pid,
                     t.Title,
                     t.Description,
                     t.CATEGORY AS Category,
                     t.PRIORITY AS Priority,
                     t.STATUS AS Status,
                     t.SUBMITTEDBYID AS SubmittedById,
                     U1.UserId AS SubmittedByName,
                     t.ASSIGNEDTO AS AssignedHelpdeskId,
                     U2.UserId AS AssignedHelpdeskName,
                     t.SUBMITTEDAT AS SubmittedAt,
                     t.RESOLVEDAT AS ResolvedAt,
                     t.CLOSEDAT AS ClosedAt,
                     t.LASTUPDATEDAT AS LastUpdatedAt,
                     t.SOLUTION AS Solution
              FROM Ticket t
              LEFT JOIN ITuser U1 ON t.SUBMITTEDBYID = U1.UserId
              LEFT JOIN ITuser U2 ON t.ASSIGNEDTO = U2.UserId
              WHERE (@Status::text IS NULL OR t.STATUS = @Status::text)
                AND (@Search::text IS NULL OR t.Title ILIKE @Search::text OR t.Description ILIKE @Search::text OR CAST(t.Pid AS TEXT) = @Search::text)
                AND (@IsAdmin::boolean = TRUE OR @IsHelpdesk::boolean = TRUE OR t.SUBMITTEDBYID = @UserId OR t.ASSIGNEDTO = @UserId)
              ORDER BY t.LASTUPDATEDAT DESC
              LIMIT @PageSize::int OFFSET @Offset::int",
            parameters,
            cancellationToken);

        return rows.Select(MapTicketResult).ToList();
    }

    public async Task<Ticket> CreateAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        ticket.Status = TicketStatus.Submitted;
        ticket.SubmittedAt = ticket.SubmittedAt == default ? DateTime.UtcNow : ticket.SubmittedAt;
        ticket.LastUpdatedAt = ticket.LastUpdatedAt == default ? DateTime.UtcNow : ticket.LastUpdatedAt;
        ticket.Solution = null;
        ticket.ResolvedAt = null;
        ticket.ClosedAt = null;

        return await Db.ExecuteInTransactionAsync(async (conn, tx, token) =>
        {
            var inserted = await conn.QueryFirstOrDefaultAsync<dynamic>(
                @"INSERT INTO Ticket
                    (Title, Description, CATEGORY, PRIORITY, STATUS, SUBMITTEDBYID, SUBMITTEDAT, ASSIGNEDTO, SOLUTION, RESOLVEDAT, CLOSEDAT, LASTUPDATEDAT)
                  VALUES
                    (@Title, @Description, @Category, @Priority, @Status, @SubmittedById, @SubmittedAt, @AssignedHelpdeskId, @Solution, NULL, NULL, @LastUpdatedAt)
                  RETURNING Pid, SUBMITTEDAT, LASTUPDATEDAT",
                new
                {
                    Title = ticket.Title,
                    Description = ticket.Description ?? string.Empty,
                    Category = ticket.Category.ToString(),
                    Priority = ticket.Priority.ToString(),
                    Status = ticket.Status.ToString(),
                    SubmittedById = ticket.SubmittedById,
                    SubmittedAt = ticket.SubmittedAt,
                    AssignedHelpdeskId = string.IsNullOrWhiteSpace(ticket.AssignedHelpdeskId) ? null : ticket.AssignedHelpdeskId,
                    Solution = (string?)null,
                    LastUpdatedAt = ticket.LastUpdatedAt
                },
                tx);

            if (inserted is null)
                throw new InvalidOperationException("Ticket creation returned no row.");

            ticket.Pid = Convert.ToInt32(inserted.pid);
            ticket.SubmittedAt = (DateTime)inserted.submittedat;
            ticket.LastUpdatedAt = (DateTime)inserted.lastupdatedat;

            await conn.ExecuteAsync(
                @"INSERT INTO TicketHistory
                    (TicketId, ChangedById, FromStatus, ToStatus, Notes, Solution, ChangedAt)
                  VALUES
                    (@TicketId, @ChangedById, 'Submitted', 'Submitted', 'Ticket created.', NULL, @ChangedAt)",
                new
                {
                    TicketId = ticket.Pid,
                    ChangedById = ticket.SubmittedById,
                    ChangedAt = ticket.SubmittedAt
                },
                tx);

            return ticket;
        }, cancellationToken);
    }

    public async Task<bool> UpdateAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        if (ticket.Pid <= 0) return false;

        var updated = await Db.ExecuteAsync(
            @"UPDATE Ticket
              SET Title = @Title,
                  Description = @Description,
                  CATEGORY = @Category,
                  PRIORITY = @Priority,
                  STATUS = @Status,
                  SUBMITTEDBYID = @SubmittedById,
                  ASSIGNEDTO = @AssignedHelpdeskId,
                  SOLUTION = @Solution,
                  RESOLVEDAT = @ResolvedAt,
                  CLOSEDAT = @ClosedAt,
                  LASTUPDATEDAT = @LastUpdatedAt
              WHERE Pid = @Pid",
            new
            {
                ticket.Title,
                Description = ticket.Description ?? string.Empty,
                Category = ticket.Category.ToString(),
                Priority = ticket.Priority.ToString(),
                Status = ticket.Status.ToString(),
                SubmittedById = ticket.SubmittedById,
                AssignedHelpdeskId = string.IsNullOrWhiteSpace(ticket.AssignedHelpdeskId) ? null : ticket.AssignedHelpdeskId,
                Solution = ticket.Solution,
                ResolvedAt = ticket.ResolvedAt,
                ClosedAt = ticket.ClosedAt,
                LastUpdatedAt = ticket.LastUpdatedAt,
                ticket.Pid
            },
            cancellationToken);

        return updated == 1;
    }

    public async Task<int> GetUnassignedCountAsync(CancellationToken cancellationToken = default)
    {
        return await Db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM Ticket WHERE ASSIGNEDTO IS NULL OR ASSIGNEDTO = ''",
            cancellationToken: cancellationToken);
    }

    public async Task<Dictionary<string, int>> GetHelpdeskLoadAsync(CancellationToken cancellationToken = default)
    {
        var rows = await Db.QueryAsync<dynamic>(
            @"SELECT ASSIGNEDTO AS HelpdeskId, COUNT(*) AS OpenCount
              FROM Ticket
              WHERE ASSIGNEDTO IS NOT NULL AND ASSIGNEDTO <> ''
                AND STATUS NOT IN ('Resolved', 'Closed')
              GROUP BY ASSIGNEDTO",
            cancellationToken: cancellationToken);

        return rows.Aggregate(
            new Dictionary<string, int>(StringComparer.Ordinal),
            (loads, row) =>
            {
                loads[Convert.ToString(row.helpdeskid) ?? string.Empty] = Convert.ToInt32(row.opencount);
                return loads;
            });
    }

    public async Task<bool> TouchAsync(int ticketId, CancellationToken ct = default)
    {
        return await Db.ExecuteAsync(
            "UPDATE Ticket SET LASTUPDATEDAT = NOW() WHERE Pid = @Id",
            new { Id = ticketId },
            ct) == 1;
    }

    public async Task<bool> AssignToHelpdeskAsync(int ticketId, string helpdeskId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(helpdeskId)) return false;

        var updated = await Db.ExecuteAsync(
            @"UPDATE Ticket
              SET ASSIGNEDTO = @HelpdeskId, STATUS = 'Open', LASTUPDATEDAT = NOW()
              WHERE Pid = @Id AND (ASSIGNEDTO IS NULL OR ASSIGNEDTO = '')",
            new { Id = ticketId, HelpdeskId = helpdeskId },
            cancellationToken);

        return updated == 1;
    }

    public async Task<bool> AssignWithHistoryAsync(
        int ticketId,
        string helpdeskId,
        string changedById,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(helpdeskId)) return false;

        return await Db.ExecuteInTransactionAsync(async (conn, tx, ct) =>
        {
            var current = await conn.QuerySingleOrDefaultAsync<dynamic>(
                "SELECT STATUS, ASSIGNEDTO FROM Ticket WHERE Pid = @Id FOR UPDATE",
                new { Id = ticketId },
                tx);

            if (current is null) return false;

            var currentlyAssigned = Convert.ToString(current.assignedto);
            if (!string.IsNullOrEmpty(currentlyAssigned)) return false;

            var now = DateTime.UtcNow;
            var updated = await conn.ExecuteAsync(
                @"UPDATE Ticket
                  SET ASSIGNEDTO = @HelpdeskId, STATUS = 'Open', LASTUPDATEDAT = @Now
                  WHERE Pid = @Id",
                new { Id = ticketId, HelpdeskId = helpdeskId, Now = now },
                tx);

            if (updated != 1) return false;

            var from = TryParseEnum<TicketStatus>(current.status) ?? TicketStatus.Submitted;

            await conn.ExecuteAsync(
                @"INSERT INTO TicketHistory
                    (TicketId, ChangedById, FromStatus, ToStatus, Notes, Solution, ChangedAt)
                  VALUES
                    (@TicketId, @ChangedById, @FromStatus, 'Open', 'Assigned to helpdesk.', NULL, @ChangedAt)",
                new
                {
                    TicketId = ticketId,
                    ChangedById = changedById,
                    FromStatus = from.ToString(),
                    ChangedAt = now
                },
                tx);

            return true;
        }, cancellationToken);
    }

    public async Task<bool> TransitionAsync(
        int ticketId,
        TicketStatus newStatus,
        string? solution,
        string? comment,
        string changedById,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(changedById)) return false;

        return await Db.ExecuteInTransactionAsync(async (conn, tx, ct) =>
        {
            var current = await conn.QuerySingleOrDefaultAsync<dynamic>(
                "SELECT STATUS, RESOLVEDAT, CLOSEDAT FROM Ticket WHERE Pid = @Id FOR UPDATE",
                new { Id = ticketId },
                tx);

            if (current is null) return false;

            var statusText = Convert.ToString((object)current.status) ?? string.Empty;
            TicketStatus from;
            if (!Enum.TryParse<TicketStatus>(statusText, ignoreCase: true, out from) || !TicketWorkflow.IsAllowed(from, newStatus)) return false;

            var now = DateTime.UtcNow;
            DateTime? currentResolvedAt = GetNullableDateTime(current.resolvedat);
            DateTime? currentClosedAt = GetNullableDateTime(current.closedat);
            var timestamps = TicketWorkflow.ApplyTimestamps(
                from,
                newStatus,
                now,
                currentResolvedAt,
                currentClosedAt);
            DateTime? resolvedAt = timestamps.ResolvedAt;
            DateTime? closedAt = timestamps.ClosedAt;

            var updated = await conn.ExecuteAsync(
                @"UPDATE Ticket
                  SET STATUS = @Status,
                      SOLUTION = @Solution,
                      RESOLVEDAT = @ResolvedAt,
                      CLOSEDAT = @ClosedAt,
                      LASTUPDATEDAT = @Now
                  WHERE Pid = @Id",
                new
                {
                    Status = newStatus.ToString(),
                    Solution = string.IsNullOrWhiteSpace(solution) ? null : solution,
                    ResolvedAt = resolvedAt,
                    ClosedAt = closedAt,
                    Now = now,
                    Id = ticketId
                },
                tx);

            if (updated != 1) return false;

            await conn.ExecuteAsync(
                @"INSERT INTO TicketHistory
                    (TicketId, ChangedById, FromStatus, ToStatus, Notes, Solution, ChangedAt)
                  VALUES
                    (@TicketId, @ChangedById, @FromStatus, @ToStatus, @Notes, @Solution, @ChangedAt)",
                new
                {
                    TicketId = ticketId,
                    ChangedById = changedById,
                    FromStatus = from.ToString(),
                    ToStatus = newStatus.ToString(),
                    Notes = string.IsNullOrWhiteSpace(comment) ? null : comment,
                    Solution = string.IsNullOrWhiteSpace(solution) ? null : solution,
                    ChangedAt = now
                },
                tx);

            return true;
        }, cancellationToken);
    }

    public async Task<List<ChartViewModel>> GetStatusDistributionAsync(
        string? interval,
        CancellationToken cancellationToken = default)
    {
        var start = interval switch
        {
            "Weekly" => DateTime.UtcNow.AddDays(-7),
            "Monthly" => DateTime.UtcNow.AddDays(-30),
            _ => (DateTime?)null
        };

        var rows = await Db.QueryAsync<dynamic>(
            @"SELECT STATUS AS Label, COUNT(*) AS Value
              FROM Ticket
              WHERE (@Start IS NULL OR SUBMITTEDAT >= @Start)
              GROUP BY STATUS
              ORDER BY Value DESC",
            new { Start = start },
            cancellationToken);

        return rows.Select((row, index) => new ChartViewModel
        {
            Label = Convert.ToString(row.label) ?? string.Empty,
            Value = Convert.ToInt32(row.value),
            Color = ChartColor(Convert.ToString(row.label) ?? string.Empty, index)
        }).ToList();
    }

    public async Task<List<ChartViewModel>> GetCategoryDistributionAsync(
        string? interval,
        CancellationToken cancellationToken = default)
    {
        var start = interval switch
        {
            "Weekly" => DateTime.UtcNow.AddDays(-7),
            "Monthly" => DateTime.UtcNow.AddDays(-30),
            _ => (DateTime?)null
        };

        var rows = await Db.QueryAsync<dynamic>(
            @"SELECT CATEGORY AS Label, COUNT(*) AS Value
              FROM Ticket
              WHERE (@Start IS NULL OR SUBMITTEDAT >= @Start)
              GROUP BY CATEGORY
              ORDER BY Value DESC",
            new { Start = start },
            cancellationToken);

        return rows.Select((row, index) => new ChartViewModel
        {
            Label = Convert.ToString(row.label) ?? string.Empty,
            Value = Convert.ToInt32(row.value),
            Color = ChartColor(Convert.ToString(row.label) ?? string.Empty, index)
        }).ToList();
    }

    private static Ticket MapTicket(dynamic row)
    {
        var submittedAt = (DateTime)row.submittedat;
        var priority = TryParseEnum<ThreatLevel>(row.priority) ?? ThreatLevel.Medium;

        return new Ticket
        {
        Pid = Convert.ToInt32(row.pid),
        Title = Convert.ToString(row.title) ?? string.Empty,
        Description = Convert.ToString(row.description) ?? string.Empty,
        Category = TryParseEnum<CategoryType>(row.category) ?? CategoryType.Other,
        Priority = priority,
        Status = TryParseEnum<TicketStatus>(row.status) ?? TicketStatus.Submitted,
        SubmittedById = Convert.ToString(row.submittedbyid) ?? string.Empty,
        SubmittedAt = submittedAt,
        SlaDueAt = TicketSla.GetDueAt(submittedAt, priority),
        SlaBreached = TicketSla.IsBreached(submittedAt, priority),
        AssignedHelpdeskId = Convert.ToString(row.assignedto),
        Solution = Convert.ToString(row.solution),
        ResolvedAt = (DateTime?)row.resolvedat,
        ClosedAt = (DateTime?)row.closedat,
        LastUpdatedAt = (DateTime)row.lastupdatedat,
        SubmittedByName = Convert.ToString(row.submittedbyname),
        AssignedHelpdeskName = Convert.ToString(row.assignedhelpdeskname),
        CommentCount = Convert.ToInt32(row.commentcount ?? 0),
        AttachmentCount = Convert.ToInt32(row.attachmentcount ?? 0)
        };
    }

    private static TicketResult MapTicketResult(dynamic row)
    {
        var submittedAt = (DateTime)row.submittedat;
        var priority = TryParseEnum<ThreatLevel>(row.priority) ?? ThreatLevel.Medium;

        return new TicketResult
        {
        Pid = Convert.ToInt32(row.pid),
        Title = Convert.ToString(row.title) ?? string.Empty,
        Description = Convert.ToString(row.description) ?? string.Empty,
        Category = Convert.ToString(row.category) ?? string.Empty,
        Priority = Convert.ToString(row.priority) ?? string.Empty,
        Status = Convert.ToString(row.status) ?? string.Empty,
        SubmittedById = Convert.ToString(row.submittedbyid) ?? string.Empty,
        SubmittedByName = Convert.ToString(row.submittedbyname),
        AssignedHelpdeskId = Convert.ToString(row.assignedhelpdeskid),
        AssignedHelpdeskName = Convert.ToString(row.assignedhelpdeskname),
        SubmittedAt = submittedAt,
        SlaDueAt = TicketSla.GetDueAt(submittedAt, priority),
        SlaBreached = TicketSla.IsBreached(submittedAt, priority),
        ResolvedAt = (DateTime?)row.resolvedat,
        ClosedAt = (DateTime?)row.closedat,
        LastUpdatedAt = (DateTime)row.lastupdatedat,
        Solution = Convert.ToString(row.solution)
        };
    }

    private static string ChartColor(string label, int index)
    {
        return label.ToLowerInvariant() switch
        {
            "critical" => "#d62728",
            "high" => "#ff7f0e",
            "medium" => "#bcbd22",
            "low" => "#2ca02c",
            "open" => "#1f77b4",
            "pending" => "#9467bd",
            "resolved" => "#17becf",
            "closed" => "#7f7f7f",
            "submitted" => "#8c564b",
            "hardware" => "#d62728",
            "network" => "#ff7f0e",
            "software" => "#bcbd22",
            "account" => "#2ca02c",
            "other" => "#7f7f7f",
            _ => new[] { "#4c78a8", "#f58518", "#54a24b", "#e45756", "#72b7b2", "#eeca3b" }[index % 6]
        };
    }

    private static DateTime? GetNullableDateTime(dynamic? value)
    {
        if (value is null || value is DBNull) return null;
        return Convert.ToDateTime(value, System.Globalization.CultureInfo.InvariantCulture);
    }

    private static T? TryParseEnum<T>(object? value) where T : struct, Enum
    {
        if (value is null) return null;

        return Enum.TryParse<T>(Convert.ToString(value), ignoreCase: true, out var result)
            ? result
            : null;
    }
}