using C300.Models;
using C300.Submissions;
using C300.Utils;
using Dapper;
using Microsoft.Extensions.Configuration;

namespace C300.Repos;

/// <summary>
/// Leave request CRUD with status workflow.
/// </summary>
public class LeaveRepository
{
    private readonly IConfiguration _config;

    public LeaveRepository(IConfiguration config) => _config = config;

    public async Task<List<LeaveRequest>> GetAllAsync(CancellationToken ct = default)
    {
        const string sql = @"SELECT LeaveID AS Pid, SubmittedById, LeaveStartDate AS From, LeaveEndDate AS To, Reason, Status,
                                    ReviewedById, ReviewNotes, SubmittedAt, ReviewedAt
                             FROM Leave ORDER BY SubmittedAt DESC";
        var rows = await Db.QueryAsync(sql, cancellationToken: ct);
        return rows.Select(Map).ToList();
    }

    public async Task<LeaveRequest?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        const string sql = @"SELECT LeaveID AS Pid, SubmittedById, LeaveStartDate AS From, LeaveEndDate AS To, Reason, Status,
                                    ReviewedById, ReviewNotes, SubmittedAt, ReviewedAt
                             FROM Leave WHERE LeaveID = @Id";
        var row = await Db.QueryFirstOrDefaultAsync(sql, new { Id = id }, ct);
        return row is null ? null : Map(row);
    }

    public async Task<bool> CreateAsync(LeaveRequest lr, CancellationToken ct = default)
    {
        const string sql = @"INSERT INTO Leave (SubmittedById, LeaveStartDate, LeaveEndDate, Reason, Status, SubmittedAt)
                             VALUES (@SubmittedById, @From, @To, @Reason, @Status, @SubmittedAt)";

        return await Db.ExecuteAsync(sql, new
        {
            lr.SubmittedById,
            From = lr.From,
            To = lr.To,
            lr.Reason,
            Status = lr.Status.ToString(),
            lr.SubmittedAt
        }, ct) == 1;
    }

    public async Task<bool> UpdateStatusAsync(int id, LeaveStatus status, string? reviewedById, string? notes, CancellationToken ct = default)
    {
        const string sql = @"UPDATE Leave SET Status = @Status, ReviewedById = @ReviewedById, ReviewNotes = @Notes, ReviewedAt = @ReviewedAt
                             WHERE LeaveID = @Id";
        return await Db.ExecuteAsync(sql, new
        {
            Status = status.ToString(),
            ReviewedById = reviewedById,
            Notes = notes,
            ReviewedAt = DateTime.UtcNow,
            Id = id
        }, ct) == 1;
    }
    public async Task<bool> UpdateDetailsAsync(int id, DateTime start, DateTime end, string reason, CancellationToken ct = default)
    {
        const string sql = @"UPDATE Leave
                            SET LeaveStartDate = @Start, LeaveEndDate = @End, Reason = @Reason
                            WHERE LeaveID = @Id";
        return await Db.ExecuteAsync(sql, new { Start = start, End = end, Reason = reason, Id = id }, ct) == 1;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        const string sql = "DELETE FROM Leave WHERE LeaveID = @Id";
        return await Db.ExecuteAsync(sql, new { Id = id }, ct) == 1;
    }

    public async Task<IEnumerable<string>> GetActiveLeaveIdsAsync(CancellationToken ct = default)
    {
        const string sql = @"
            SELECT SubmittedById FROM Leave
            WHERE Status = 'Approved'
              AND LeaveStartDate <= @Now
              AND LeaveEndDate >= @Now";
        var rows = await Db.QueryAsync(sql, new { Now = DateTime.UtcNow }, ct);
        var ids = rows.Select(r => (string)r.submittedbyid).Where(x => !string.IsNullOrEmpty(x)).ToList();
        return ids;
    }

    private static LeaveRequest Map(dynamic r) => new()
    {
        Pid = r.pid,
        SubmittedById = r.submittedbyid,
        From = r.from,
        To = r.to,
        Reason = r.reason,
        Status = (LeaveStatus)Enum.Parse(typeof(LeaveStatus), r.status, ignoreCase: true),
        ReviewedById = r.reviewedbyid,
        ReviewNotes = r.reviewnotes,
        SubmittedAt = r.submittedat,
        ReviewedAt = r.reviewedat
    };
}
