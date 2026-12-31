using C300.Models;
using C300.Utils;

namespace C300.Repos;

public class EmailTemplateRepository
{
    public async Task<List<EmailTemplate>> GetPublishedAsync(CancellationToken cancellationToken = default)
    {
        var rows = await Db.QueryAsync<dynamic>(
            @"SELECT Pid, Code, Subject, Body, IsPublished, CreatedAt, UpdatedAt
              FROM EmailTemplate
              WHERE IsPublished = TRUE
              ORDER BY Code",
            cancellationToken);
        return rows.Select(Map).ToList();
    }

    public async Task<EmailTemplate?> GetByCodeAsync(string code, bool includeUnpublished, CancellationToken cancellationToken = default)
    {
        var row = await Db.QueryFirstOrDefaultAsync<dynamic>(
            @"SELECT Pid, Code, Subject, Body, IsPublished, CreatedAt, UpdatedAt
              FROM EmailTemplate
              WHERE Code = @Code AND (IsPublished = TRUE OR @IncludeUnpublished)",
            new { Code = code, IncludeUnpublished = includeUnpublished },
            cancellationToken);
        return row is null ? null : Map(row);
    }

    private static EmailTemplate Map(dynamic row) => new()
    {
        Pid = Convert.ToInt32(row.pid),
        Code = Convert.ToString(row.code) ?? string.Empty,
        Subject = Convert.ToString(row.subject) ?? string.Empty,
        Body = Convert.ToString(row.body) ?? string.Empty,
        IsPublished = Convert.ToBoolean(row.ispublished),
        CreatedAt = (DateTime)row.createdat,
        UpdatedAt = (DateTime)row.updatedat
    };
}
