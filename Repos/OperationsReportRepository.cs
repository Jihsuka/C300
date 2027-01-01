using C300.Models;
using C300.Utils;

namespace C300.Repos;

public class OperationsReportRepository
{
    public async Task<OperationsReportViewModel> GetAsync(CancellationToken cancellationToken = default)
    {
        var summary = await Db.QueryFirstOrDefaultAsync<dynamic>(
            @"SELECT COUNT(*) FILTER (WHERE status = 'Open')::int AS Open,
                     COUNT(*) FILTER (WHERE status = 'Resolved')::int AS Resolved,
                     COUNT(*) FILTER (WHERE status = 'Closed')::int AS Closed,
                     COUNT(*) FILTER (WHERE status = 'Open' AND assignedto IS NULL)::int AS UnassignedOpen
              FROM ticket",
            new { },
            cancellationToken);

        var categoryRows = await Db.QueryAsync<dynamic>(
            @"SELECT category, COUNT(*)::int AS Count
              FROM ticket
              GROUP BY category
              ORDER BY Count DESC
              LIMIT 10",
            new { },
            cancellationToken);

        var csat = await Db.QueryFirstOrDefaultAsync<dynamic>(
            @"SELECT COUNT(*)::int AS Surveys,
                     COUNT(SubmittedAt)::int AS Submitted,
                     ROUND(AVG(Score)::numeric, 2) AS Average
              FROM CsatSurvey",
            new { },
            cancellationToken);

        return new OperationsReportViewModel
        {
            Open = Convert.ToInt32(summary.open ?? 0),
            Resolved = Convert.ToInt32(summary.resolved ?? 0),
            Closed = Convert.ToInt32(summary.closed ?? 0),
            UnassignedOpen = Convert.ToInt32(summary.unassignedopen ?? 0),
            CsatSurveys = Convert.ToInt32(csat.surveys ?? 0),
            CsatSubmitted = Convert.ToInt32(csat.submitted ?? 0),
            CsatAverage = csat.average is null or DBNull ? null : Convert.ToDouble(csat.average),
            TopCategories = categoryRows.Select(row => new CategoryCount
            {
                Category = Convert.ToString(row.category) ?? string.Empty,
                Count = Convert.ToInt32(row.count)
            }).ToList()
        };
    }
}
