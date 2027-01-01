using C300.Models;
using C300.Submissions;
using C300.Utils;
using Dapper;
using Npgsql;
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
                     s.response_due_at AS sla_response_due_at,
                     s.resolution_due_at AS sla_resolution_due_at,
                     s.first_response_at AS sla_first_response_at,
                     s.resolved_at AS sla_resolved_at,
                     s.closed_at AS sla_closed_at,
                     s.state AS sla_state,
                     s.escalated_at AS sla_escalated_at,
                     COALESCE((SELECT COUNT(*) FROM TicketComment c WHERE c.TicketId = t.Pid), 0) AS CommentCount,
                     COALESCE((SELECT COUNT(*) FROM TicketAttachment a WHERE a.TicketId = t.Pid), 0) AS AttachmentCount
              FROM Ticket t
              LEFT JOIN ticket_sla s ON s.ticket_id = t.Pid
              WHERE t.Pid = @Id",
            new { Id = ticketId },
            cancellationToken);

        return row is null ? null : MapTicket(row);
    }

    public async Task<Ticket?> GetIncludingMetaAsync(int ticketId, CancellationToken cancellationToken = default)
    {
        var row = await Db.QueryFirstOrDefaultAsync<dynamic>(
            @"SELECT t.*,
                     s.response_due_at AS sla_response_due_at,
                     s.resolution_due_at AS sla_resolution_due_at,
                     s.first_response_at AS sla_first_response_at,
                     s.resolved_at AS sla_resolved_at,
                     s.closed_at AS sla_closed_at,
                     s.state AS sla_state,
                     s.escalated_at AS sla_escalated_at,
                     U1.UserId AS SubmittedByName,
                     U2.UserId AS AssignedHelpdeskName,
                     COALESCE((SELECT COUNT(*) FROM TicketComment c WHERE c.TicketId = t.Pid), 0) AS CommentCount,
                     COALESCE((SELECT COUNT(*) FROM TicketAttachment a WHERE a.TicketId = t.Pid), 0) AS AttachmentCount
              FROM Ticket t
              LEFT JOIN ticket_sla s ON s.ticket_id = t.Pid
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
        string? priorityFilter = null,
        string? categoryFilter = null,
        string? assignedToFilter = null,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var parameters = new Dictionary<string, object?>
        {
            ["Status"] = statusFilter?.ToString(),
            ["Search"] = string.IsNullOrWhiteSpace(search) ? null : $"%{search.Trim()}%",
            ["Priority"] = string.IsNullOrWhiteSpace(priorityFilter) ? null : priorityFilter,
            ["Category"] = string.IsNullOrWhiteSpace(categoryFilter) ? null : categoryFilter,
            ["AssignedTo"] = string.IsNullOrWhiteSpace(assignedToFilter) ? null : assignedToFilter,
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
                     t.SOLUTION AS Solution,
                     t.IMPACT AS Impact,
                     t.URGENCY AS Urgency,
                     t.LOCATION AS Location,
                     t.ASSETTAG AS AssetTag,
                     t.CIID AS CiId,
                     t.DUPLICATEOF AS DuplicateOfId,
                     s.response_due_at AS sla_response_due_at,
                     s.resolution_due_at AS sla_resolution_due_at,
                     s.first_response_at AS sla_first_response_at,
                     s.resolved_at AS sla_resolved_at,
                     s.closed_at AS sla_closed_at,
                     s.state AS sla_state,
                     s.escalated_at AS sla_escalated_at
              FROM Ticket t
              LEFT JOIN ticket_sla s ON s.ticket_id = t.Pid
              LEFT JOIN ITuser U1 ON t.SUBMITTEDBYID = U1.UserId
              LEFT JOIN ITuser U2 ON t.ASSIGNEDTO = U2.UserId
              WHERE (@Status::text IS NULL OR t.STATUS = @Status::text)
                AND (@Search::text IS NULL OR t.Title ILIKE @Search::text OR t.Description ILIKE @Search::text OR CAST(t.Pid AS TEXT) = @Search::text)
                AND (@Priority::text IS NULL OR t.PRIORITY = @Priority::text)
                AND (@Category::text IS NULL OR t.CATEGORY = @Category::text)
                AND (
                    @AssignedTo::text IS NULL
                    OR @AssignedTo::text = ''
                    OR (@AssignedTo::text = '__unassigned__' AND (t.ASSIGNEDTO IS NULL OR t.ASSIGNEDTO = ''))
                    OR t.ASSIGNEDTO = @AssignedTo::text
                )
                AND (@IsAdmin::boolean = TRUE OR @IsHelpdesk::boolean = TRUE OR t.SUBMITTEDBYID = @UserId OR t.ASSIGNEDTO = @UserId)
              ORDER BY t.LASTUPDATEDAT DESC
              LIMIT @PageSize::int OFFSET @Offset::int",
            parameters,
            cancellationToken);

        return rows.Select(MapTicketResult).ToList();
    }

    public async Task<List<SavedView>> GetSavedViewsAsync(string userId, CancellationToken cancellationToken = default)
    {
        var rows = await Db.QueryAsync<dynamic>(
            @"SELECT pid, name, status, priority, category, assignedto, search
              FROM saved_view
              WHERE userid = @UserId
              ORDER BY name",
            new { UserId = userId },
            cancellationToken);

        return rows.Select(MapSavedView).ToList();
    }

    public async Task<SavedView?> GetSavedViewAsync(string userId, int savedViewId, CancellationToken cancellationToken = default)
    {
        var row = await Db.QueryFirstOrDefaultAsync<dynamic>(
            @"SELECT pid, name, status, priority, category, assignedto, search
              FROM saved_view
              WHERE pid = @Pid AND userid = @UserId",
            new { Pid = savedViewId, UserId = userId },
            cancellationToken);

        return row is null ? null : MapSavedView(row);
    }

    public async Task<bool> SaveSavedViewAsync(string userId, SavedView view, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(view.Name)) return false;

        return await Db.ExecuteAsync(
            @"INSERT INTO saved_view
                (userid, name, status, priority, category, assignedto, search)
              VALUES
                (@UserId, @Name, @Status, @Priority, @Category, @AssignedTo, @Search)
              ON CONFLICT (userid, name) DO UPDATE
              SET status = EXCLUDED.status,
                  priority = EXCLUDED.priority,
                  category = EXCLUDED.category,
                  assignedto = EXCLUDED.assignedto,
                  search = EXCLUDED.search",
            new
            {
                UserId = userId,
                Name = view.Name.Trim(),
                Status = view.Status,
                Priority = view.Priority,
                Category = view.Category,
                AssignedTo = view.AssignedTo,
                Search = view.Search
            },
            cancellationToken) == 1;
    }

    public async Task<bool> DeleteAsync(int ticketId, CancellationToken ct = default)
    {
        return await Db.ExecuteAsync("DELETE FROM Ticket WHERE Pid = @Id", new { Id = ticketId }, ct) == 1;
    }

    public async Task<bool> DeleteSavedViewAsync(string userId, int savedViewId, CancellationToken cancellationToken = default)
    {
        return await Db.ExecuteAsync(
            "DELETE FROM saved_view WHERE pid = @Pid AND userid = @UserId",
            new { Pid = savedViewId, UserId = userId },
            cancellationToken) == 1;
    }

    private static SavedView MapSavedView(dynamic row) => new()
    {
        Pid = Convert.ToInt32(row.pid),
        Name = Convert.ToString(row.name) ?? string.Empty,
        Status = Convert.ToString(row.status),
        Priority = Convert.ToString(row.priority),
        Category = Convert.ToString(row.category),
        AssignedTo = Convert.ToString(row.assignedto),
        Search = Convert.ToString(row.search)
    };

    public async Task<Ticket?> GetByShareTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        var id = await Db.ExecuteScalarAsync<int?>(
            "SELECT Pid FROM Ticket WHERE SHARETOKEN = @Token",
            new { Token = token },
            cancellationToken);
        return id is null ? null : await GetByIdAsync(id.Value, cancellationToken);
    }

    public async Task<bool> SetShareTokenAsync(int ticketId, string token, CancellationToken cancellationToken = default)
    {
        if (ticketId <= 0 || string.IsNullOrWhiteSpace(token)) return false;
        return await Db.ExecuteAsync(
            "UPDATE Ticket SET SHARETOKEN = @Token, LASTUPDATEDAT = NOW() WHERE Pid = @Id AND (SHARETOKEN IS NULL OR SHARETOKEN = @Token)",
            new { Token = token, Id = ticketId },
            cancellationToken) == 1;
    }

    public async Task<Ticket> CreateAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        ticket.Status = TicketStatus.Submitted;
        ticket.SubmittedAt = ticket.SubmittedAt == default ? DateTime.UtcNow : ticket.SubmittedAt;
        ticket.LastUpdatedAt = ticket.LastUpdatedAt == default ? DateTime.UtcNow : ticket.LastUpdatedAt;
        ticket.Solution = null;
        ticket.ResolvedAt = null;
        ticket.ClosedAt = null;
        ticket.ShareToken = string.IsNullOrWhiteSpace(ticket.ShareToken) ? Guid.NewGuid().ToString("N") : ticket.ShareToken;

        return await Db.ExecuteInTransactionAsync(async (conn, tx, token) =>
        {
            var inserted = await conn.QueryFirstOrDefaultAsync<dynamic>(
                @"INSERT INTO Ticket
                    (Title, Description, CATEGORY, PRIORITY, STATUS, IMPACT, URGENCY, LOCATION, ASSETTAG, CIID, DUPLICATEOF, CUSTOMFIELDS, SUBMITTEDBYID, SUBMITTEDAT, ASSIGNEDTO, SOLUTION, RESOLVEDAT, CLOSEDAT, LASTUPDATEDAT, SHARETOKEN)
                  VALUES
                    (@Title, @Description, @Category, @Priority, @Status, @Impact, @Urgency, @Location, @AssetTag, @CiId, @DuplicateOfId, @CustomFields, @SubmittedById, @SubmittedAt, @AssignedHelpdeskId, @Solution, NULL, NULL, @LastUpdatedAt, @ShareToken)
                  RETURNING Pid, SUBMITTEDAT, LASTUPDATEDAT",
                new
                {
                    Title = ticket.Title,
                    Description = ticket.Description ?? string.Empty,
                    Category = ticket.Category.ToString(),
                    Priority = ticket.Priority.ToString(),
                    Impact = ticket.Impact.ToString(),
                    Urgency = ticket.Urgency.ToString(),
                    Location = ticket.Location,
                    AssetTag = ticket.AssetTag,
                    CiId = ticket.CiId,
                    DuplicateOfId = ticket.DuplicateOfId,
                    CustomFields = CustomFields.ToJson(ticket.CustomFields),
                    Status = ticket.Status.ToString(),
                    SubmittedById = ticket.SubmittedById,
                    SubmittedAt = ticket.SubmittedAt,
                    AssignedHelpdeskId = string.IsNullOrWhiteSpace(ticket.AssignedHelpdeskId) ? null : ticket.AssignedHelpdeskId,
                    Solution = (string?)null,
                    LastUpdatedAt = ticket.LastUpdatedAt,
                    ShareToken = ticket.ShareToken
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

            await AddSlaForNewTicketAsync(conn, tx, ticket, cancellationToken);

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
                  IMPACT = @Impact,
                  URGENCY = @Urgency,
                  LOCATION = @Location,
                  ASSETTAG = @AssetTag,
                  CIID = @CiId,
                  DUPLICATEOF = @DuplicateOfId,
                  CUSTOMFIELDS = @CustomFields,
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
                Impact = ticket.Impact.ToString(),
                Urgency = ticket.Urgency.ToString(),
                Location = ticket.Location,
                AssetTag = ticket.AssetTag,
                CiId = ticket.CiId,
                DuplicateOfId = ticket.DuplicateOfId,
                CustomFields = CustomFields.ToJson(ticket.CustomFields),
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

    public async Task<bool> UpdateTriageAsync(Ticket ticket, string changedById, CancellationToken cancellationToken = default)
    {
        if (ticket.Pid <= 0 || string.IsNullOrWhiteSpace(changedById)) return false;

        return await Db.ExecuteInTransactionAsync(async (conn, tx, ct) =>
        {
            var updated = await conn.ExecuteAsync(
                @"UPDATE Ticket
                  SET IMPACT = @Impact,
                      URGENCY = @Urgency,
                      LOCATION = @Location,
                      ASSETTAG = @AssetTag,
                      CIID = @CiId,
                      CUSTOMFIELDS = @CustomFields,
                      LASTUPDATEDAT = @Now
                  WHERE Pid = @Id",
                new
                {
                    Impact = ticket.Impact.ToString(),
                    Urgency = ticket.Urgency.ToString(),
                    Location = ticket.Location,
                    AssetTag = ticket.AssetTag,
                    CiId = ticket.CiId,
                    CustomFields = CustomFields.ToJson(ticket.CustomFields),
                    Now = DateTime.UtcNow,
                    Id = ticket.Pid
                },
                tx);
            if (updated != 1) return false;

            var current = await conn.QuerySingleOrDefaultAsync<dynamic>(
                "SELECT STATUS FROM Ticket WHERE Pid = @Id",
                new { Id = ticket.Pid },
                tx);
            if (current is null) return false;
            var status = Convert.ToString(current.status) ?? "Submitted";

            await conn.ExecuteAsync(
                @"INSERT INTO TicketHistory
                    (TicketId, ChangedById, FromStatus, ToStatus, Notes, Solution, ChangedAt)
                  VALUES
                    (@TicketId, @ChangedById, @FromStatus, @ToStatus, 'Triage updated.', NULL, @ChangedAt)",
                new
                {
                    TicketId = ticket.Pid,
                    ChangedById = changedById,
                    FromStatus = status,
                    ToStatus = status,
                    ChangedAt = DateTime.UtcNow
                },
                tx);

            return true;
        }, cancellationToken);
    }

    public async Task<bool> LinkTicketsAsync(
        int ticketId,
        int relatedTicketId,
        string linkType,
        string changedById,
        CancellationToken cancellationToken = default)
    {
        if (ticketId <= 0 || relatedTicketId <= 0 || ticketId == relatedTicketId) return false;
        if (!new[] { "RelatesTo", "Duplicate", "Cause" }.Contains(linkType)) return false;

        return await Db.ExecuteInTransactionAsync(async (conn, tx, ct) =>
        {
            var result = await conn.ExecuteAsync(
                @"INSERT INTO TicketLink (TicketId, RelatedTicketId, LinkType, CreatedById, CreatedAt)
                  VALUES (@TicketId, @RelatedTicketId, @LinkType, @ChangedById, @Now)
                  ON CONFLICT (TicketId, RelatedTicketId, LinkType) DO NOTHING",
                new
                {
                    TicketId = ticketId,
                    RelatedTicketId = relatedTicketId,
                    LinkType = linkType,
                    ChangedById = changedById,
                    Now = DateTime.UtcNow
                },
                tx);
            return result == 1;
        }, cancellationToken);
    }

    public async Task<List<TicketLink>> GetLinksAsync(int ticketId, CancellationToken cancellationToken = default)
    {
        var rows = await Db.QueryAsync<dynamic>(
            @"SELECT l.Pid, l.TicketId, l.RelatedTicketId, l.LinkType, l.CreatedById, l.CreatedAt,
                     t.Title AS RelatedTitle, t.Status AS RelatedStatus
              FROM TicketLink l
              JOIN Ticket t ON t.Pid = l.RelatedTicketId
              WHERE l.TicketId = @Id
              ORDER BY l.CreatedAt DESC",
            new { Id = ticketId },
            cancellationToken);

        return rows.Select(row => new TicketLink
        {
            Pid = Convert.ToInt32(row.pid),
            TicketId = Convert.ToInt32(row.ticketid),
            RelatedTicketId = Convert.ToInt32(row.relatedticketid),
            LinkType = Convert.ToString(row.linktype) ?? string.Empty,
            CreatedById = Convert.ToString(row.createdbyid) ?? string.Empty,
            CreatedAt = (DateTime)row.createdat,
            RelatedTitle = Convert.ToString(row.relatedtitle),
            RelatedStatus = Convert.ToString(row.relatedstatus)
        }).ToList();
    }

    public async Task<bool> MergeDuplicateAsync(
        int sourceId,
        int targetId,
        string changedById,
        string? comment,
        CancellationToken cancellationToken = default)
    {
        if (sourceId <= 0 || targetId <= 0 || sourceId == targetId || string.IsNullOrWhiteSpace(changedById)) return false;

        return await Db.ExecuteInTransactionAsync(async (conn, tx, ct) =>
        {
            var source = await conn.QuerySingleOrDefaultAsync<dynamic>(
                "SELECT STATUS, DUPLICATEOF FROM Ticket WHERE Pid = @Id FOR UPDATE",
                new { Id = sourceId },
                tx);
            if (source is null) return false;

            var existingDuplicateOf = Convert.ToString(source.duplicateof);
            if (!string.IsNullOrWhiteSpace(existingDuplicateOf)) return false;

            var target = await conn.QuerySingleOrDefaultAsync<dynamic>(
                "SELECT PID FROM Ticket WHERE Pid = @Id",
                new { Id = targetId },
                tx);
            if (target is null) return false;

            var now = DateTime.UtcNow;

            await conn.ExecuteAsync("UPDATE TicketAttachment SET TicketId = @Target WHERE TicketId = @Source",
                new { Target = targetId, Source = sourceId }, tx);

            await conn.ExecuteAsync(
                @"INSERT INTO TicketComment (TicketId, AuthorId, AuthorName, AuthorRole, Body, PostedAt, IsInternal)
                  SELECT @Target, AuthorId, AuthorName, AuthorRole, Body, PostedAt, IsInternal
                  FROM TicketComment WHERE TicketId = @Source",
                new { Target = targetId, Source = sourceId }, tx);

            await conn.ExecuteAsync(
                @"INSERT INTO TicketLink (TicketId, RelatedTicketId, LinkType, CreatedById, CreatedAt)
                  SELECT @Target, RelatedTicketId, LinkType, @ChangedById, @Now
                  FROM TicketLink WHERE TicketId = @Source
                  ON CONFLICT (TicketId, RelatedTicketId, LinkType) DO NOTHING",
                new { Target = targetId, Source = sourceId, ChangedById = changedById, Now = now }, tx);

            await conn.ExecuteAsync(
                @"INSERT INTO TicketLink (TicketId, RelatedTicketId, LinkType, CreatedById, CreatedAt)
                  VALUES (@Source, @Target, 'Duplicate', @ChangedById, @Now)
                  ON CONFLICT (TicketId, RelatedTicketId, LinkType) DO NOTHING",
                new { Source = sourceId, Target = targetId, ChangedById = changedById, Now = now }, tx);

            await conn.ExecuteAsync(
                @"INSERT INTO TicketLink (TicketId, RelatedTicketId, LinkType, CreatedById, CreatedAt)
                  VALUES (@Target, @Source, 'Duplicate', @ChangedById, @Now)
                  ON CONFLICT (TicketId, RelatedTicketId, LinkType) DO NOTHING",
                new { Source = sourceId, Target = targetId, ChangedById = changedById, Now = now }, tx);

            await conn.ExecuteAsync(
                @"UPDATE Ticket
                  SET STATUS = 'Closed',
                      SOLUTION = CONCAT('Duplicate of #', @Target),
                      DUPLICATEOF = @Target,
                      CLOSEDAT = @Now,
                      LASTUPDATEDAT = @Now
                  WHERE Pid = @Source",
                new { Source = sourceId, Target = targetId, Now = now }, tx);

            await conn.ExecuteAsync(
                @"INSERT INTO TicketHistory
                    (TicketId, ChangedById, FromStatus, ToStatus, Notes, Solution, ChangedAt)
                  VALUES
                    (@TicketId, @ChangedById, @FromStatus, 'Closed', @Notes, NULL, @ChangedAt)",
                new
                {
                    TicketId = sourceId,
                    ChangedById = changedById,
                    FromStatus = Convert.ToString(source.status) ?? "Submitted",
                    Notes = $"Merged duplicate into #{targetId}." + (string.IsNullOrWhiteSpace(comment) ? string.Empty : " " + comment),
                    ChangedAt = now
                }, tx);

            return true;
        }, cancellationToken);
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

    public async Task<bool> ReassignWithHistoryAsync(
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

            var assigned = Convert.ToString(current.assignedto);
            if (string.IsNullOrEmpty(assigned)) return false;

            var statusText = Convert.ToString(current.status) ?? string.Empty;
            if (statusText.Equals("Closed", StringComparison.OrdinalIgnoreCase)
                || statusText.Equals("Resolved", StringComparison.OrdinalIgnoreCase))
                return false;

            var now = DateTime.UtcNow;
            var updated = await conn.ExecuteAsync(
                @"UPDATE Ticket
                  SET ASSIGNEDTO = @HelpdeskId, LASTUPDATEDAT = @Now
                  WHERE Pid = @Id",
                new { Id = ticketId, HelpdeskId = helpdeskId, Now = now },
                tx);
            if (updated != 1) return false;

            await conn.ExecuteAsync(
                @"INSERT INTO TicketHistory
                    (TicketId, ChangedById, FromStatus, ToStatus, Notes, Solution, ChangedAt)
                  VALUES
                    (@TicketId, @ChangedById, @FromStatus, @FromStatus, @Notes, NULL, @ChangedAt)",
                new
                {
                    TicketId = ticketId,
                    ChangedById = changedById,
                    FromStatus = statusText,
                    Notes = $"Reassigned from {assigned} to {helpdeskId}.",
                    ChangedAt = now
                },
                tx);

            return true;
        }, cancellationToken);
    }

    public async Task<bool> UnassignWithHistoryAsync(
        int ticketId,
        string changedById,
        CancellationToken cancellationToken = default)
    {
        return await Db.ExecuteInTransactionAsync(async (conn, tx, ct) =>
        {
            var current = await conn.QuerySingleOrDefaultAsync<dynamic>(
                "SELECT STATUS, ASSIGNEDTO FROM Ticket WHERE Pid = @Id FOR UPDATE",
                new { Id = ticketId },
                tx);
            if (current is null) return false;

            var assigned = Convert.ToString(current.assignedto);
            if (string.IsNullOrEmpty(assigned)) return false;

            var statusText = Convert.ToString(current.status) ?? string.Empty;
            if (statusText.Equals("Closed", StringComparison.OrdinalIgnoreCase)
                || statusText.Equals("Resolved", StringComparison.OrdinalIgnoreCase))
                return false;

            var now = DateTime.UtcNow;
            var updated = await conn.ExecuteAsync(
                @"UPDATE Ticket
                  SET ASSIGNEDTO = NULL, LASTUPDATEDAT = @Now
                  WHERE Pid = @Id",
                new { Id = ticketId, Now = now },
                tx);
            if (updated != 1) return false;

            await conn.ExecuteAsync(
                @"INSERT INTO TicketHistory
                    (TicketId, ChangedById, FromStatus, ToStatus, Notes, Solution, ChangedAt)
                  VALUES
                    (@TicketId, @ChangedById, @FromStatus, @FromStatus, @Notes, NULL, @ChangedAt)",
                new
                {
                    TicketId = ticketId,
                    ChangedById = changedById,
                    FromStatus = statusText,
                    Notes = $"Unassigned from {assigned}.",
                    ChangedAt = now
                },
                tx);

            return true;
        }, cancellationToken);
    }

    public async Task<List<RoutingRule>> GetRoutingRulesAsync(CancellationToken cancellationToken = default)
    {
        var rows = await Db.QueryAsync<dynamic>(
            @"SELECT pid, category, priority, helpdeskid, is_active
              FROM routing_rule
              WHERE is_active
              ORDER BY pid",
            cancellationToken: cancellationToken);

        return rows.Select(row => new RoutingRule
        {
            Pid = Convert.ToInt32(row.pid),
            Category = Convert.ToString(row.category) ?? string.Empty,
            Priority = Convert.ToString(row.priority),
            HelpdeskId = Convert.ToString(row.helpdeskid) ?? string.Empty,
            IsActive = Convert.ToBoolean(row.is_active)
        }).ToList();
    }

    public async Task<bool> TransitionAsync(
        int ticketId,
        TicketStatus newStatus,
        string? solution,
        string? comment,
        string changedById,
        CancellationToken cancellationToken = default,
        CategoryType category = CategoryType.Other)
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
            if (!Enum.TryParse<TicketStatus>(statusText, ignoreCase: true, out from) || !TicketWorkflow.IsAllowed(category, from, newStatus)) return false;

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

            await ApplyTransitionSlaAsync(conn, tx, ticketId, from, newStatus, now, cancellationToken);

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
            "Quarterly" => DateTime.UtcNow.AddDays(-90),
            "Yearly" => DateTime.UtcNow.AddDays(-365),
            _ => (DateTime?)null
        };

        var rows = await Db.QueryAsync<dynamic>(
            @"SELECT STATUS AS Label, COUNT(*) AS Value
              FROM Ticket
              WHERE (@Start::timestamptz IS NULL OR SUBMITTEDAT >= @Start::timestamptz)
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
            "Quarterly" => DateTime.UtcNow.AddDays(-90),
            "Yearly" => DateTime.UtcNow.AddDays(-365),
            _ => (DateTime?)null
        };

        var rows = await Db.QueryAsync<dynamic>(
            @"SELECT CATEGORY AS Label, COUNT(*) AS Value
              FROM Ticket
              WHERE (@Start::timestamptz IS NULL OR SUBMITTEDAT >= @Start::timestamptz)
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

    private TimeZoneInfo SlaTimeZone() =>
        TimeZoneInfo.FindSystemTimeZoneById(_config["Sla:TimeZone"] ?? "Asia/Kuala_Lumpur");

    private TimeSpan SlaWorkStart() =>
        TimeSpan.TryParse(_config["Sla:WorkStart"], out var start) ? start : TimeSpan.FromHours(9);

    private TimeSpan SlaWorkEnd() =>
        TimeSpan.TryParse(_config["Sla:WorkEnd"], out var end) ? end : TimeSpan.FromHours(17);

    private static async Task<SlaPolicy?> GetPolicyOnConnAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction tx,
        ThreatLevel priority,
        string? category,
        CancellationToken ct)
    {
        var row = await conn.QuerySingleOrDefaultAsync<dynamic>(
            @"SELECT * FROM sla_policy
              WHERE is_active
                AND priority = @Priority
                AND (category = @Category OR category IS NULL)
              ORDER BY CASE WHEN category = @Category THEN 0 ELSE 1 END, pid
              LIMIT 1",
            new { Priority = priority.ToString(), Category = category },
            tx);

        return row is null ? null : MapSlaPolicy(row);
    }

    private static SlaPolicy MapSlaPolicy(dynamic row) => new()
    {
        Pid = Convert.ToInt32(row.pid),
        Priority = TryParseEnum<ThreatLevel>(row.priority) ?? ThreatLevel.Medium,
        Category = Convert.ToString(row.category),
        ResponseMinutes = Convert.ToInt32(row.response_minutes),
        ResolutionMinutes = Convert.ToInt32(row.resolution_minutes),
        EscalateAfterResponseMinutes = GetNullableInt(row.escalate_after_response_minutes),
        IsActive = Convert.ToBoolean(row.is_active)
    };

    private static async Task<HashSet<DateOnly>> GetClosedDatesOnConnAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction tx,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken ct)
    {
        var rows = await conn.QueryAsync<dynamic>(
            "SELECT calendar_date FROM business_calendar WHERE is_closed AND calendar_date BETWEEN @From AND @To",
            new { From = fromUtc.Date, To = toUtc.Date },
            tx);

        return rows
            .Select(row => (DateOnly)DateOnly.FromDateTime(Convert.ToDateTime(row.calendar_date)))
            .ToHashSet();
    }

    private static async Task<HashSet<DateOnly>> GetClosedDatesAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken ct)
    {
        var rows = await Db.QueryAsync<dynamic>(
            "SELECT calendar_date FROM business_calendar WHERE is_closed AND calendar_date BETWEEN @From AND @To",
            new { From = fromUtc.Date, To = toUtc.Date },
            ct);

        return rows
            .Select(row => (DateOnly)DateOnly.FromDateTime(Convert.ToDateTime(row.calendar_date)))
            .ToHashSet();
    }

    private (DateTime ResponseDue, DateTime ResolutionDue) CalculateSlaTimes(
        DateTime startUtc,
        SlaPolicy policy,
        IReadOnlySet<DateOnly> closedDates)
    {
        var zone = SlaTimeZone();
        return (
            SlaCalculator.AddBusinessMinutes(startUtc, policy.ResponseMinutes, zone, SlaWorkStart(), SlaWorkEnd(), closedDates),
            SlaCalculator.AddBusinessMinutes(startUtc, policy.ResolutionMinutes, zone, SlaWorkStart(), SlaWorkEnd(), closedDates));
    }

    private async Task AddSlaForNewTicketAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction tx,
        Ticket ticket,
        CancellationToken ct)
    {
        var policy = await GetPolicyOnConnAsync(conn, tx, ticket.Priority, ticket.Category.ToString(), ct);
        if (policy is null) return;

        var closed = await GetClosedDatesOnConnAsync(
            conn,
            tx,
            ticket.SubmittedAt.AddDays(-1),
            ticket.SubmittedAt.AddDays(90),
            ct);
        var (responseDue, resolutionDue) = CalculateSlaTimes(ticket.SubmittedAt, policy, closed);
        var now = DateTime.UtcNow;

        await conn.ExecuteAsync(
            @"INSERT INTO ticket_sla
                (ticket_id, policy_pid, response_due_at, resolution_due_at, first_response_at, resolved_at, closed_at, state, escalated_at, created_at, updated_at)
              VALUES
                (@TicketId, @PolicyPid, @ResponseDue, @ResolutionDue, NULL, NULL, NULL, 'OnTrack', NULL, @Now, @Now)",
            new
            {
                TicketId = ticket.Pid,
                PolicyPid = policy.Pid,
                ResponseDue = responseDue,
                ResolutionDue = resolutionDue,
                Now = now
            },
            tx);

        ticket.FirstResponseAt = null;
        ticket.ResponseDueAt = responseDue;
        ticket.ResolutionDueAt = resolutionDue;
        ticket.SlaDueAt = responseDue;
        ticket.SlaBreached = false;
        ticket.SlaState = TicketSlaState.OnTrack;
        ticket.SlaEscalatedAt = null;
    }

    private async Task ApplyTransitionSlaAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction tx,
        int ticketId,
        TicketStatus from,
        TicketStatus to,
        DateTime now,
        CancellationToken ct)
    {
        var ticket = await conn.QuerySingleOrDefaultAsync<dynamic>(
            "SELECT PRIORITY, CATEGORY, SUBMITTEDAT, RESOLVEDAT, CLOSEDAT FROM Ticket WHERE Pid = @Id",
            new { Id = ticketId },
            tx);
        if (ticket is null) return;

        var priority = TryParseEnum<ThreatLevel>(ticket.priority) ?? ThreatLevel.Medium;
        var category = Convert.ToString(ticket.category);
        var policy = await GetPolicyOnConnAsync(conn, tx, priority, category, ct);
        if (policy is null) return;

        if (to is TicketStatus.Resolved or TicketStatus.Closed)
        {
            var resolved = GetNullableDateTime(ticket.resolvedat);
            var closed = GetNullableDateTime(ticket.closedat);
            if (to == TicketStatus.Closed && closed is null) closed = now;
            if (to == TicketStatus.Resolved) closed = null;

            await conn.ExecuteAsync(
                "UPDATE ticket_sla SET resolved_at = @Resolved, closed_at = @Closed, state = 'Completed', updated_at = @Now WHERE ticket_id = @Id",
                new { Resolved = resolved, Closed = closed, Now = now, Id = ticketId },
                tx);
            return;
        }

        if (from is TicketStatus.Resolved or TicketStatus.Closed)
        {
            var closed = await GetClosedDatesOnConnAsync(
                conn,
                tx,
                now.AddDays(-1),
                now.AddDays(90),
                ct);
            var zone = SlaTimeZone();
            var responseDue = SlaCalculator.AddBusinessMinutes(now, policy.ResponseMinutes, zone, SlaWorkStart(), SlaWorkEnd(), closed);
            var resolutionDue = SlaCalculator.AddBusinessMinutes(now, policy.ResolutionMinutes, zone, SlaWorkStart(), SlaWorkEnd(), closed);
            await conn.ExecuteAsync(
                @"UPDATE ticket_sla
                  SET response_due_at = @ResponseDue,
                      resolution_due_at = @ResolutionDue,
                      first_response_at = COALESCE(first_response_at, @Now),
                      state = 'OnTrack',
                      escalated_at = NULL,
                      updated_at = @Now
                  WHERE ticket_id = @Id",
                new { ResponseDue = responseDue, ResolutionDue = resolutionDue, Now = now, Id = ticketId },
                tx);
            return;
        }

        await RefreshSlaOnConnAsync(conn, tx, ticketId, now, ct);
    }

    private async Task<SlaRefreshResult?> RefreshSlaOnConnAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction tx,
        int ticketId,
        DateTime now,
        CancellationToken ct)
    {
        var row = await conn.QuerySingleOrDefaultAsync<dynamic>(
            @"SELECT s.*,
                     p.pid AS policy_pid,
                     p.priority AS policy_priority,
                     p.category AS policy_category,
                     p.response_minutes,
                     p.resolution_minutes,
                     p.escalate_after_response_minutes,
                     t.Pid AS TicketId,
                     t.Title,
                     t.STATUS,
                     t.ASSIGNEDTO,
                     t.SUBMITTEDBYID,
                     t.SUBMITTEDAT AS submittedat
              FROM ticket_sla s
              JOIN sla_policy p ON p.pid = s.policy_pid
              JOIN Ticket t ON t.Pid = s.ticket_id
              WHERE s.ticket_id = @Id",
            new { Id = ticketId },
            tx);

        if (row is null) return null;

        var policy = new SlaPolicy
        {
            Pid = Convert.ToInt32(row.policy_pid),
            Priority = TryParseEnum<ThreatLevel>(row.policy_priority) ?? ThreatLevel.Medium,
            Category = Convert.ToString(row.policy_category),
            ResponseMinutes = Convert.ToInt32(row.response_minutes),
            ResolutionMinutes = Convert.ToInt32(row.resolution_minutes),
            EscalateAfterResponseMinutes = GetNullableInt(row.escalate_after_response_minutes),
            IsActive = true
        };

        var submittedAt = (DateTime)row.submittedat;
        var closed = await GetClosedDatesOnConnAsync(
            conn,
            tx,
            submittedAt.AddDays(-1),
            submittedAt.AddDays(90),
            ct);
        var (responseDue, resolutionDue) = CalculateSlaTimes(submittedAt, policy, closed);
        var firstResponse = GetNullableDateTime(row.first_response_at);
        var resolved = GetNullableDateTime(row.resolved_at);
        var closedAt = GetNullableDateTime(row.closed_at);
        var previousEscalatedAt = GetNullableDateTime(row.escalated_at);
        var newlyBreached = previousEscalatedAt is null
                            && resolved is null
                            && closedAt is null
                            && ((firstResponse is null && now >= responseDue) || now >= resolutionDue);

        var state = TicketSlaState.OnTrack;
        if (resolved is not null || closedAt is not null)
        {
            state = TicketSlaState.Completed;
        }
        else if ((firstResponse is null && now >= responseDue) || now >= resolutionDue)
        {
            state = TicketSlaState.Breached;
        }
        else if (policy.EscalateAfterResponseMinutes is int threshold
                 && responseDue - now <= TimeSpan.FromMinutes(threshold))
        {
            state = TicketSlaState.AtRisk;
        }

        if (state is TicketSlaState.Breached or TicketSlaState.Escalated)
        {
            if (previousEscalatedAt is null)
            {
                state = TicketSlaState.Escalated;
                previousEscalatedAt = now;
            }
            else
            {
                state = TicketSlaState.Escalated;
            }
        }
        else
        {
            previousEscalatedAt = null;
        }

        await conn.ExecuteAsync(
            @"UPDATE ticket_sla
              SET response_due_at = @ResponseDue,
                  resolution_due_at = @ResolutionDue,
                  first_response_at = @FirstResponse,
                  resolved_at = @Resolved,
                  closed_at = @Closed,
                  state = @State,
                  escalated_at = @EscalatedAt,
                  updated_at = @Now
              WHERE ticket_id = @Id",
            new
            {
                ResponseDue = responseDue,
                ResolutionDue = resolutionDue,
                FirstResponse = firstResponse,
                Resolved = resolved,
                Closed = closedAt,
                State = state.ToString(),
                EscalatedAt = previousEscalatedAt,
                Now = now,
                Id = ticketId
            },
            tx);

        return new SlaRefreshResult
        {
            TicketId = Convert.ToInt32(row.ticketid),
            Title = Convert.ToString(row.title) ?? string.Empty,
            Status = Convert.ToString(row.status) ?? string.Empty,
            AssignedHelpdeskId = Convert.ToString(row.assignedto),
            RequesterId = Convert.ToString(row.submittedbyid) ?? string.Empty,
            State = state,
            Notify = newlyBreached
        };
    }

    private static TicketSlaState ParseSlaState(dynamic? value)
    {
        var text = Convert.ToString((object)value) ?? string.Empty;
        return Enum.TryParse<TicketSlaState>(text, ignoreCase: true, out var state)
            ? state
            : TicketSlaState.OnTrack;
    }

    private static int? GetNullableInt(dynamic? value)
    {
        if (value is null || value is DBNull) return null;
        return Convert.ToInt32(value);
    }

    public async Task<bool> RecordFirstResponseAsync(
        int ticketId,
        DateTime now,
        CancellationToken cancellationToken = default)
    {
        var changed = await Db.ExecuteAsync(
            "UPDATE ticket_sla SET first_response_at = COALESCE(first_response_at, @Now), updated_at = @Now WHERE ticket_id = @Id",
            new { Now = now, Id = ticketId },
            cancellationToken);
        if (changed == 0) return false;

        await RefreshTicketSlaAsync(ticketId, now, cancellationToken);
        return true;
    }

    public async Task<SlaRefreshResult?> RefreshTicketSlaAsync(
        int ticketId,
        DateTime now,
        CancellationToken cancellationToken = default)
    {
        var result = await Db.ExecuteInTransactionAsync(
            async (conn, tx, ct) => await RefreshSlaOnConnAsync(conn, tx, ticketId, now, ct),
            cancellationToken);
        return result;
    }

    public async Task<List<SlaTicket>> GetActiveSlaTicketsAsync(CancellationToken cancellationToken = default)
    {
        var rows = await Db.QueryAsync<dynamic>(
            @"SELECT t.Pid AS TicketId,
                     t.Title,
                     t.STATUS AS Status,
                     t.ASSIGNEDTO AS AssignedHelpdeskId,
                     t.SUBMITTEDBYID AS RequesterId,
                     s.state AS State
              FROM ticket_sla s
              JOIN Ticket t ON t.Pid = s.ticket_id
              WHERE t.STATUS IN ('Open', 'Pending')
                AND s.state <> 'Completed'",
            cancellationToken: cancellationToken);

        return rows.Select(row => new SlaTicket
        {
            TicketId = Convert.ToInt32(row.ticketid),
            Title = Convert.ToString(row.title) ?? string.Empty,
            Status = Convert.ToString(row.status) ?? string.Empty,
            AssignedHelpdeskId = Convert.ToString(row.assignedhelpdeskid),
            RequesterId = Convert.ToString(row.requesterid) ?? string.Empty,
            State = ParseSlaState(row.state)
        }).ToList();
    }

    private static Ticket MapTicket(dynamic row)
    {
        var submittedAt = (DateTime)row.submittedat;
        var priority = TryParseEnum<ThreatLevel>(row.priority) ?? ThreatLevel.Medium;
        var responseDue = ToDisplayLocal(GetNullableDateTime(row.sla_response_due_at));
        var resolutionDue = ToDisplayLocal(GetNullableDateTime(row.sla_resolution_due_at));
        var firstResponse = ToDisplayLocal(GetNullableDateTime(row.sla_first_response_at));
        var escalatedAt = ToDisplayLocal(GetNullableDateTime(row.sla_escalated_at));
        var state = ParseSlaState(row.sla_state);

        return new Ticket
        {
        Pid = Convert.ToInt32(row.pid),
        Title = Convert.ToString(row.title) ?? string.Empty,
        Description = Convert.ToString(row.description) ?? string.Empty,
        Category = TryParseEnum<CategoryType>(row.category) ?? CategoryType.Other,
        Priority = priority,
        Impact = TryParseEnum<ImpactLevel>(row.impact) ?? ImpactLevel.Medium,
        Urgency = TryParseEnum<UrgencyLevel>(row.urgency) ?? UrgencyLevel.Medium,
        Location = Convert.ToString(row.location) ?? string.Empty,
        AssetTag = Convert.ToString(row.assettag),
        CiId = Convert.ToString(row.ciid),
        DuplicateOfId = GetNullableInt(row.duplicateof),
        CustomFields = CustomFields.FromJson(Convert.ToString(row.customfields)),
        Status = TryParseEnum<TicketStatus>(row.status) ?? TicketStatus.Submitted,
        SubmittedById = Convert.ToString(row.submittedbyid) ?? string.Empty,
        SubmittedAt = submittedAt,
        SlaDueAt = responseDue ?? TicketSla.GetDueAt(submittedAt, priority),
        SlaBreached = state is TicketSlaState.Breached or TicketSlaState.Escalated,
        FirstResponseAt = firstResponse,
        ResponseDueAt = responseDue,
        ResolutionDueAt = resolutionDue,
        SlaState = state,
        SlaEscalatedAt = escalatedAt,
        AssignedHelpdeskId = Convert.ToString(row.assignedto),
        Solution = Convert.ToString(row.solution),
        ResolvedAt = (DateTime?)row.resolvedat,
        ClosedAt = (DateTime?)row.closedat,
        LastUpdatedAt = (DateTime)row.lastupdatedat,
        ShareToken = Convert.ToString(row.sharetoken),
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
        var responseDue = ToDisplayLocal(GetNullableDateTime(row.sla_response_due_at));
        var resolutionDue = ToDisplayLocal(GetNullableDateTime(row.sla_resolution_due_at));
        var firstResponse = ToDisplayLocal(GetNullableDateTime(row.sla_first_response_at));
        var escalatedAt = ToDisplayLocal(GetNullableDateTime(row.sla_escalated_at));
        var state = ParseSlaState(row.sla_state);

        return new TicketResult
        {
        Pid = Convert.ToInt32(row.pid),
        Title = Convert.ToString(row.title) ?? string.Empty,
        Description = Convert.ToString(row.description) ?? string.Empty,
        Category = Convert.ToString(row.category) ?? string.Empty,
        Priority = Convert.ToString(row.priority) ?? string.Empty,
        Impact = Convert.ToString(row.impact) ?? string.Empty,
        Urgency = Convert.ToString(row.urgency) ?? string.Empty,
        Location = Convert.ToString(row.location) ?? string.Empty,
        AssetTag = Convert.ToString(row.assettag),
        CiId = Convert.ToString(row.ciid),
        DuplicateOfId = GetNullableInt(row.duplicateof),
        Status = Convert.ToString(row.status) ?? string.Empty,
        SubmittedById = Convert.ToString(row.submittedbyid) ?? string.Empty,
        SubmittedByName = Convert.ToString(row.submittedbyname),
        AssignedHelpdeskId = Convert.ToString(row.assignedhelpdeskid),
        AssignedHelpdeskName = Convert.ToString(row.assignedhelpdeskname),
        SubmittedAt = submittedAt,
        SlaDueAt = responseDue ?? TicketSla.GetDueAt(submittedAt, priority),
        SlaBreached = state is TicketSlaState.Breached or TicketSlaState.Escalated,
        FirstResponseAt = firstResponse,
        ResponseDueAt = responseDue,
        ResolutionDueAt = resolutionDue,
        SlaState = state,
        SlaEscalatedAt = escalatedAt,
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

    private static DateTime? ToDisplayLocal(DateTime? value)
    {
        if (value is null) return null;
        return value.Value.Kind == DateTimeKind.Utc
            ? TimeZoneInfo.ConvertTimeFromUtc(value.Value, TimeZoneInfo.Local)
            : value.Value;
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