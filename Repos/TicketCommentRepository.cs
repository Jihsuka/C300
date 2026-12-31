using C300.Models;
using C300.Submissions;
using C300.Utils;
using Dapper;

namespace C300.Repos;

/// <summary>
/// Ticket comment + history + attachment access.
/// </summary>
public class TicketCommentRepository
{
    private readonly IConfiguration _config;
    public TicketCommentRepository(IConfiguration config) => _config = config;

    public async Task<List<TicketComment>> GetForTicketAsync(int ticketId, bool includeInternal, CancellationToken ct = default)
    {
        string sql = "SELECT * FROM TicketComment WHERE TicketId = @Id AND (IsInternal = false OR @IncludeInternal) ORDER BY PostedAt ASC";

        var rows = await Db.QueryAsync(sql, new { Id = ticketId, IncludeInternal = includeInternal }, ct);
        return rows.Select(r => new TicketComment
        {
            Pid = r.pid,
            TicketId = r.ticketid,
            AuthorId = r.authorid,
            AuthorName = r.authorname,
            AuthorRole = (AppRole)Enum.Parse(typeof(AppRole), r.authorrole, ignoreCase: true),
            Body = r.body,
            PostedAt = r.postedat,
            IsInternal = r.isinternal,
            MessageId = Convert.ToString(r.messageid),
            InReplyTo = Convert.ToString(r.inreplyto)
        }).ToList();
    }

    public async Task<bool> CreateAsync(TicketComment c, CancellationToken ct = default)
    {
        const string sql = @"INSERT INTO TicketComment
                             (TicketId, AuthorId, AuthorName, AuthorRole, Body, PostedAt, IsInternal, MessageId, InReplyTo)
                             VALUES
                             (@TicketId, @AuthorId, @AuthorName, @AuthorRole, @Body, @PostedAt, @IsInternal, @MessageId, @InReplyTo)";
        return await Db.ExecuteAsync(sql, new
        {
            c.TicketId,
            c.AuthorId,
            c.AuthorName,
            AuthorRole = c.AuthorRole.ToString(),
            c.Body,
            c.PostedAt,
            IsInternal = c.IsInternal,
            c.MessageId,
            c.InReplyTo
        }, ct) == 1;
    }
}
