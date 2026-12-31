using C300.Models;
using C300.Submissions;
using C300.Utils;
using Dapper;

namespace C300.Repos;

public class TicketHistoryRepository
{
    private readonly IConfiguration _config;
    public TicketHistoryRepository(IConfiguration config) => _config = config;

    public async Task<List<TicketHistoryEntry>> GetForTicketAsync(int ticketId, CancellationToken ct = default)
    {
        const string sql = "SELECT * FROM TicketHistory WHERE TicketId = @Id ORDER BY ChangedAt DESC";
        var rows = await Db.QueryAsync(sql, new { Id = ticketId }, ct);
        return rows.Select(Map).ToList();
    }

    public async Task<bool> CreateAsync(TicketHistoryEntry entry, CancellationToken ct = default)
    {
        const string sql = @"INSERT INTO TicketHistory (TicketId, ChangedById, FromStatus, ToStatus, Notes, Solution, ChangedAt)
                             VALUES (@TicketId, @ChangedById, @FromStatus, @ToStatus, @Notes, @Solution, @ChangedAt)";
        return await Db.ExecuteAsync(sql, new
        {
            entry.TicketId,
            entry.ChangedById,
            FromStatus = entry.FromStatus?.ToString(),
            ToStatus = entry.ToStatus.ToString(),
            entry.Notes,
            entry.Solution,
            entry.ChangedAt
        }, ct) == 1;
    }

    private static TicketHistoryEntry Map(dynamic r)
    {
        var fromString = r.fromstatus?.ToString() ?? string.Empty;
        var toString = r.tostatus?.ToString() ?? string.Empty;

        TicketStatus? from = null;
        if (!string.IsNullOrEmpty(fromString) && Enum.IsDefined(typeof(TicketStatus), fromString))
            from = (TicketStatus)Enum.Parse(typeof(TicketStatus), fromString, ignoreCase: true);

        TicketStatus to = TicketStatus.Submitted;
        if (!string.IsNullOrEmpty(toString) && Enum.IsDefined(typeof(TicketStatus), toString))
            to = (TicketStatus)Enum.Parse(typeof(TicketStatus), toString, ignoreCase: true);

        return new TicketHistoryEntry
        {
            Pid = r.pid,
            TicketId = r.ticketid,
            ChangedById = r.changedbyid,
            FromStatus = from,
            ToStatus = to,
            Notes = r.notes,
            Solution = r.solution,
            ChangedAt = r.changedat
        };
    }
}
