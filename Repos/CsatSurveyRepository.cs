using C300.Models;
using C300.Utils;

namespace C300.Repos;

public class CsatSurveyRepository
{
    public async Task<CsatSurvey> GetOrCreateByTicketAsync(int ticketId, CancellationToken cancellationToken = default)
    {
        var row = await Db.QueryFirstOrDefaultAsync<dynamic>(
            @"SELECT Pid, TicketId, Token, Score, Comment, SubmittedAt, CreatedAt, SentAt
              FROM CsatSurvey WHERE TicketId = @TicketId",
            new { TicketId = ticketId },
            cancellationToken);

        if (row is not null)
            return Map(row);

        var token = Guid.NewGuid().ToString("N");
        await Db.ExecuteAsync(
            @"INSERT INTO CsatSurvey (TicketId, Token) VALUES (@TicketId, @Token)",
            new { TicketId = ticketId, Token = token },
            cancellationToken);

        return await GetOrCreateByTicketAsync(ticketId, cancellationToken);
    }

    public async Task<CsatSurvey?> GetByTicketIdAsync(int ticketId, CancellationToken cancellationToken = default)
    {
        var row = await Db.QueryFirstOrDefaultAsync<dynamic>(
            @"SELECT Pid, TicketId, Token, Score, Comment, SubmittedAt, CreatedAt, SentAt
              FROM CsatSurvey WHERE TicketId = @TicketId",
            new { TicketId = ticketId },
            cancellationToken);
        return row is null ? null : Map(row);
    }

    public async Task<CsatSurvey?> GetByTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        var row = await Db.QueryFirstOrDefaultAsync<dynamic>(
            @"SELECT Pid, TicketId, Token, Score, Comment, SubmittedAt, CreatedAt, SentAt
              FROM CsatSurvey WHERE Token = @Token",
            new { Token = token },
            cancellationToken);
        return row is null ? null : Map(row);
    }

    public async Task<bool> SubmitAsync(string token, int? score, string? comment, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token) || score is null || score < 1 || score > 5) return false;

        return await Db.ExecuteAsync(
            @"UPDATE CsatSurvey
              SET Score = @Score, Comment = @Comment, SubmittedAt = NOW()
              WHERE Token = @Token AND SubmittedAt IS NULL",
            new { Token = token, Score = score, Comment = comment },
            cancellationToken) == 1;
    }

    public async Task MarkSentAsync(int pid, CancellationToken cancellationToken = default)
    {
        await Db.ExecuteAsync(
            "UPDATE CsatSurvey SET SentAt = NOW() WHERE Pid = @Pid",
            new { Pid = pid },
            cancellationToken);
    }

    public async Task<CsatReportViewModel> GetReportAsync(CancellationToken cancellationToken = default)
    {
        var summary = await Db.QueryFirstOrDefaultAsync<dynamic>(
            @"SELECT COUNT(*)::int AS Total,
                     COUNT(Score)::int AS Submitted,
                     ROUND(AVG(Score)::numeric, 2) AS Average,
                     (COUNT(*) - COUNT(Score))::int AS Pending
              FROM CsatSurvey",
            new { },
            cancellationToken);

        var rows = await Db.QueryAsync<dynamic>(
            @"SELECT s.TicketId, t.Title AS TicketTitle, s.Score, s.Comment, s.SubmittedAt
              FROM CsatSurvey s
              JOIN ticket t ON t.pid = s.TicketId
              ORDER BY s.SubmittedAt DESC NULLS LAST, s.Pid DESC
              LIMIT 25",
            new { },
            cancellationToken);

        var report = new CsatReportViewModel
        {
            TotalSurveys = Convert.ToInt32(summary.total ?? 0),
            SubmittedCount = Convert.ToInt32(summary.submitted ?? 0),
            AverageScore = summary.average is null or DBNull ? null : Convert.ToDouble(summary.average),
            PendingCount = Convert.ToInt32(summary.pending ?? 0),
            Recent = rows.Select(row => new RecentCsat
            {
                TicketId = Convert.ToInt32(row.ticketid),
                TicketTitle = Convert.ToString(row.tickettitle) ?? string.Empty,
                Score = row.score is null or DBNull ? null : Convert.ToInt32(row.score),
                Comment = Convert.ToString(row.comment),
                SubmittedAt = row.submittedat is null or DBNull ? null : (DateTime)row.submittedat
            }).ToList()
        };

        return report;
    }

    private static CsatSurvey Map(dynamic row) => new()
    {
        Pid = Convert.ToInt32(row.pid),
        TicketId = Convert.ToInt32(row.ticketid),
        Token = Convert.ToString(row.token) ?? string.Empty,
        Score = row.score is null or DBNull ? null : Convert.ToInt32(row.score),
        Comment = Convert.ToString(row.comment),
        SubmittedAt = row.submittedat is null or DBNull ? null : (DateTime)row.submittedat,
        CreatedAt = (DateTime)row.createdat,
        SentAt = row.sentat is null or DBNull ? null : (DateTime)row.sentat
    };
}
