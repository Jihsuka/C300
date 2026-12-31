using C300.Models;
using C300.Utils;

namespace C300.Repos;

public class AuditLogRepository
{
    public async Task LogAsync(string entityType, int entityId, string action, string? userId, string? details, CancellationToken cancellationToken = default)
    {
        await Db.ExecuteAsync(
            @"INSERT INTO AuditEvent (EntityType, EntityId, Action, UserId, Details)
              VALUES (@EntityType, @EntityId, @Action, @UserId, @Details)",
            new { EntityType = entityType, EntityId = entityId, Action = action, UserId = userId, Details = details },
            cancellationToken);
    }

    public async Task<List<AuditEvent>> GetRecentAsync(int take, CancellationToken cancellationToken = default)
    {
        var rows = await Db.QueryAsync<dynamic>(
            @"SELECT Pid, EntityType, EntityId, Action, UserId, Details, CreatedAt
              FROM AuditEvent
              ORDER BY CreatedAt DESC, Pid DESC
              LIMIT @Take",
            new { Take = take },
            cancellationToken);

        return rows.Select(row => new AuditEvent
        {
            Pid = Convert.ToInt32(row.pid),
            EntityType = Convert.ToString(row.entitytype) ?? string.Empty,
            EntityId = Convert.ToInt32(row.entityid),
            Action = Convert.ToString(row.action) ?? string.Empty,
            UserId = Convert.ToString(row.userid),
            Details = Convert.ToString(row.details),
            CreatedAt = (DateTime)row.createdat
        }).ToList();
    }

    public async Task<List<AuditEvent>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await Db.QueryAsync<dynamic>(
            @"SELECT Pid, EntityType, EntityId, Action, UserId, Details, CreatedAt
              FROM AuditEvent
              ORDER BY CreatedAt DESC, Pid DESC",
            new { },
            cancellationToken);

        return rows.Select(row => new AuditEvent
        {
            Pid = Convert.ToInt32(row.pid),
            EntityType = Convert.ToString(row.entitytype) ?? string.Empty,
            EntityId = Convert.ToInt32(row.entityid),
            Action = Convert.ToString(row.action) ?? string.Empty,
            UserId = Convert.ToString(row.userid),
            Details = Convert.ToString(row.details),
            CreatedAt = (DateTime)row.createdat
        }).ToList();
    }
}
