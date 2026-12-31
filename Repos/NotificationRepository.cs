using C300.Models;
using C300.Submissions;
using C300.Utils;
using Dapper;
using Microsoft.Extensions.Configuration;

namespace C300.Repos;

public interface INotificationRepository
{
    Task<List<Notification>> GetActiveAsync(CancellationToken ct = default);
    Task<List<Notification>> GetTopActiveAsync(int top, CancellationToken ct = default);
    Task<bool> CreateAsync(Notification n, CancellationToken ct = default);
    Task<bool> MarkReadAsync(string userId, int notificationId, CancellationToken ct = default);
}

public class NotificationRepository : INotificationRepository
{
    private readonly IConfiguration _config;

    public NotificationRepository(IConfiguration config) => _config = config;

    public async Task<List<Notification>> GetActiveAsync(CancellationToken ct = default)
    {
        const string sql = @"SELECT * FROM Notification
                             WHERE IsActive IS TRUE
                               AND StartsAt <= @Now
                               AND (ExpiresAt IS NULL OR ExpiresAt > @Now)
                             ORDER BY PinPriority DESC, CreatedAt DESC";
        var rows = await Db.QueryAsync(sql, new { Now = DateTime.UtcNow }, ct);
        return rows.Select(Map).ToList();
    }

    public async Task<List<Notification>> GetTopActiveAsync(int top, CancellationToken ct = default)
    {
        const string sql = @"SELECT * FROM Notification
                             WHERE IsActive IS TRUE
                               AND StartsAt <= @Now
                               AND (ExpiresAt IS NULL OR ExpiresAt > @Now)
                             ORDER BY PinPriority DESC, CreatedAt DESC
                             LIMIT @Top";
        var rows = await Db.QueryAsync(sql, new { Top = top, Now = DateTime.UtcNow }, ct);
        return rows.Select(Map).ToList();
    }

    public async Task<bool> CreateAsync(Notification n, CancellationToken ct = default)
    {
        const string sql = @"INSERT INTO Notification (Type, Title, Body, RelatedTicketId, PinPriority, StartsAt, ExpiresAt, IsActive, CreatedById, CreatedAt)
                             VALUES (@Type, @Title, @Body, @RelatedTicketId, @PinPriority, @StartsAt, @ExpiresAt, @IsActive, @CreatedById, @CreatedAt)";
        return await Db.ExecuteAsync(sql, new
        {
            Type = n.Type.ToString(),
            n.Title,
            n.Body,
            n.RelatedTicketId,
            n.PinPriority,
            StartsAt = n.StartsAt != default ? n.StartsAt : DateTime.UtcNow,
            n.ExpiresAt,
            IsActive = n.IsActive,
            n.CreatedById,
            CreatedAt = n.CreatedAt != default ? n.CreatedAt : DateTime.UtcNow
        }, ct) == 1;
    }

    public async Task<bool> MarkReadAsync(string userId, int notificationId, CancellationToken ct = default)
    {
        const string sql = @"UPDATE UserNotification SET Status = 'Read', ReadAt = NOW()
                              WHERE UserId = @UserId AND NotificationId = @NotificationId";
        return await Db.ExecuteAsync(sql, new { UserId = userId, NotificationId = notificationId }, ct) > 0;
    }

    public async Task<List<Notification>> GetForUserAsync(string userId, CancellationToken ct = default)
    {
        const string sql = @"SELECT N.*, UN.Status AS ReadStatus, UN.ReadAt AS ReadAt
                            FROM Notification N
                            JOIN UserNotification UN ON UN.NotificationId = N.Pid
                            WHERE UN.UserId = @UserId
                              AND (N.ExpiresAt IS NULL OR N.ExpiresAt > NOW())
                            ORDER BY N.PinPriority DESC, N.CreatedAt DESC";
        var rows = await Db.QueryAsync(sql, new { UserId = userId }, ct);
        return rows.Select(r =>
        {
            var notification = (Notification)Map(r);
            notification.IsRead = Convert.ToString(r.readstatus) == "Read";
            notification.ReadAt = r.readat is DBNull ? null : (DateTime?)r.readat;
            return notification;
        }).ToList();
    }

    public async Task<bool> CreateForUserAsync(Notification n, string userId, CancellationToken ct = default)
    {
        return await Db.ExecuteInTransactionAsync(async (conn, tx, ct2) =>
        {
            var pid = await conn.ExecuteScalarAsync<int>(
                @"INSERT INTO Notification
                    (Type, Title, Body, RelatedTicketId, PinPriority, StartsAt, ExpiresAt, IsActive, CreatedById, CreatedAt)
                  VALUES
                    (@Type, @Title, @Body, @RelatedTicketId, @PinPriority, @StartsAt, @ExpiresAt, @IsActive, @CreatedById, @CreatedAt)
                  RETURNING Pid",
                new
                {
                    Type = n.Type.ToString(),
                    n.Title,
                    n.Body,
                    n.RelatedTicketId,
                    n.PinPriority,
                    StartsAt = n.StartsAt != default ? n.StartsAt : DateTime.UtcNow,
                    n.ExpiresAt,
                    IsActive = n.IsActive,
                    n.CreatedById,
                    CreatedAt = n.CreatedAt != default ? n.CreatedAt : DateTime.UtcNow
                },
                tx);

            await conn.ExecuteAsync(
                @"INSERT INTO UserNotification (NotificationId, UserId, Status, DeliveredAt)
                  VALUES (@NotificationId, @UserId, 'Unread', NOW())",
                new { NotificationId = pid, UserId = userId },
                tx);

            return Convert.ToInt32(pid) > 0;
        }, ct);
    }

    public async Task<int> CreateForAllAsync(Notification n, CancellationToken ct = default)
    {
        return await Db.ExecuteInTransactionAsync(async (conn, tx, ct2) =>
        {
            var pid = await conn.ExecuteScalarAsync<int>(
                @"INSERT INTO Notification
                    (Type, Title, Body, RelatedTicketId, PinPriority, StartsAt, ExpiresAt, IsActive, CreatedById, CreatedAt)
                  VALUES
                    (@Type, @Title, @Body, @RelatedTicketId, @PinPriority, @StartsAt, @ExpiresAt, @IsActive, @CreatedById, @CreatedAt)
                  RETURNING Pid",
                new
                {
                    Type = n.Type.ToString(),
                    n.Title,
                    n.Body,
                    n.RelatedTicketId,
                    n.PinPriority,
                    StartsAt = n.StartsAt != default ? n.StartsAt : DateTime.UtcNow,
                    n.ExpiresAt,
                    IsActive = n.IsActive,
                    n.CreatedById,
                    CreatedAt = n.CreatedAt != default ? n.CreatedAt : DateTime.UtcNow
                },
                tx);

            await conn.ExecuteAsync(
                @"INSERT INTO UserNotification (NotificationId, UserId, Status, DeliveredAt)
                  SELECT @NotificationId, U.UserId, 'Unread', NOW()
                  FROM ITuser U",
                new { NotificationId = pid },
                tx);

            return Convert.ToInt32(pid);
        }, ct);
    }

    private static Notification Map(dynamic r) => new()
    {
        Pid = r.pid,
        Type = (NotificationType)Enum.Parse(typeof(NotificationType), r.type, ignoreCase: true),
        Title = r.title,
        Body = r.body,
        RelatedTicketId = r.relatedticketid,
        PinPriority = r.pinpriority,
        StartsAt = r.startsat,
        ExpiresAt = r.expiresat,
        IsActive = r.isactive,
        CreatedById = r.createdbyid,
        CreatedAt = r.createdat
    };
}
