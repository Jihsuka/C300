using C300.Models;
using C300.Submissions;
using C300.Utils;

namespace C300.Repos;

public class KnowledgeArticleRepository
{
    public async Task<List<KnowledgeArticle>> GetPublishedAsync(string? search, string? category, CancellationToken cancellationToken = default)
    {
        var sql = @"SELECT a.Pid, a.TITLE, a.BODY, a.CATEGORY, a.ISPUBLISHED, a.CREATEDBYID,
                           a.CREATEDAT, a.UPDATEDAT,
                           (SELECT COUNT(*) FROM TicketKnowledgeLink l WHERE l.ARTICLEID = a.Pid) AS LinkedTicketCount
                    FROM KnowledgeArticle a
                    WHERE a.ISPUBLISHED = TRUE";
        if (!string.IsNullOrWhiteSpace(search))
            sql += @" AND (a.TITLE ILIKE @Search OR a.BODY ILIKE @Search OR a.CATEGORY ILIKE @Search)";
        if (!string.IsNullOrWhiteSpace(category))
            sql += @" AND a.CATEGORY = @Category";
        sql += @" ORDER BY a.CREATEDAT DESC";

        var rows = await Db.QueryAsync<dynamic>(
            sql,
            new
            {
                Search = string.IsNullOrWhiteSpace(search) ? null : $"%{search}%",
                Category = string.IsNullOrWhiteSpace(category) ? null : category
            },
            cancellationToken);

        return rows.Select(MapArticle).ToList();
    }

    public async Task<KnowledgeArticle?> GetAsync(int id, bool includeUnpublished, CancellationToken cancellationToken = default)
    {
        var row = await Db.QueryFirstOrDefaultAsync<dynamic>(
            @"SELECT a.Pid, a.TITLE, a.BODY, a.CATEGORY, a.ISPUBLISHED, a.CREATEDBYID,
                     a.CREATEDAT, a.UPDATEDAT,
                     (SELECT COUNT(*) FROM TicketKnowledgeLink l WHERE l.ARTICLEID = a.Pid) AS LinkedTicketCount
              FROM KnowledgeArticle a
              WHERE a.Pid = @Id AND (a.ISPUBLISHED = TRUE OR @IncludeUnpublished)",
            new { Id = id, IncludeUnpublished = includeUnpublished },
            cancellationToken);

        return row is null ? null : MapArticle(row);
    }

    public async Task<int?> CreateAsync(KnowledgeArticle article, CancellationToken cancellationToken = default)
    {
        return await Db.ExecuteScalarAsync<int>(
            @"INSERT INTO KnowledgeArticle
                (TITLE, BODY, CATEGORY, ISPUBLISHED, CREATEDBYID, CREATEDAT, UPDATEDAT)
              VALUES
                (@Title, @Body, @Category, @IsPublished, @CreatedById, @CreatedAt, @UpdatedAt)
              RETURNING Pid",
            new
            {
                article.Title,
                article.Body,
                article.Category,
                article.IsPublished,
                article.CreatedById,
                article.CreatedAt,
                article.UpdatedAt
            },
            cancellationToken);
    }

    public async Task<bool> UpdateAsync(KnowledgeArticle article, CancellationToken cancellationToken = default)
    {
        return await Db.ExecuteAsync(
            @"UPDATE KnowledgeArticle
              SET TITLE = @Title, BODY = @Body, CATEGORY = @Category,
                  ISPUBLISHED = @IsPublished, UPDATEDAT = @UpdatedAt
              WHERE Pid = @Pid",
            new
            {
                article.Title,
                article.Body,
                article.Category,
                article.IsPublished,
                article.UpdatedAt,
                article.Pid
            },
            cancellationToken) == 1;
    }

    public async Task<bool> SetPublishedAsync(int id, bool isPublished, CancellationToken cancellationToken = default)
    {
        return await Db.ExecuteAsync(
            "UPDATE KnowledgeArticle SET ISPUBLISHED = @IsPublished, UPDATEDAT = @UpdatedAt WHERE Pid = @Id",
            new { Id = id, IsPublished = isPublished, UpdatedAt = DateTime.UtcNow },
            cancellationToken) == 1;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        return await Db.ExecuteAsync("DELETE FROM KnowledgeArticle WHERE Pid = @Id", new { Id = id }, cancellationToken) == 1;
    }

    public async Task<bool> LinkTicketAsync(int ticketId, int articleId, string changedById, CancellationToken cancellationToken = default)
    {
        if (ticketId <= 0 || articleId <= 0 || string.IsNullOrWhiteSpace(changedById)) return false;

        return await Db.ExecuteAsync(
            @"INSERT INTO TicketKnowledgeLink (TicketId, ArticleId, CreatedById, CreatedAt)
              VALUES (@TicketId, @ArticleId, @CreatedById, @Now)
              ON CONFLICT (TicketId, ArticleId) DO NOTHING",
            new { TicketId = ticketId, ArticleId = articleId, CreatedById = changedById, Now = DateTime.UtcNow },
            cancellationToken) == 1;
    }

    public async Task<List<TicketKnowledgeLink>> GetLinksForTicketAsync(int ticketId, CancellationToken cancellationToken = default)
    {
        var rows = await Db.QueryAsync<dynamic>(
            @"SELECT l.Pid, l.TicketId, l.ArticleId, l.CreatedById, l.CreatedAt,
                     a.Title AS ArticleTitle, a.Category AS ArticleCategory, a.IsPublished AS ArticlePublished
              FROM TicketKnowledgeLink l
              JOIN KnowledgeArticle a ON a.Pid = l.ArticleId
              WHERE l.TicketId = @Id
              ORDER BY l.CreatedAt DESC",
            new { Id = ticketId },
            cancellationToken);

        return rows.Select(row => new TicketKnowledgeLink
        {
            Pid = Convert.ToInt32(row.pid),
            TicketId = Convert.ToInt32(row.ticketid),
            ArticleId = Convert.ToInt32(row.articleid),
            CreatedById = Convert.ToString(row.createdbyid) ?? string.Empty,
            CreatedAt = (DateTime)row.createdat,
            ArticleTitle = Convert.ToString(row.articletitle),
            ArticleCategory = Convert.ToString(row.articlecategory),
            ArticlePublished = Convert.ToBoolean(row.articlepublished)
        }).ToList();
    }

    public async Task<List<TicketKnowledgeLink>> GetTicketsForArticleAsync(int articleId, CancellationToken cancellationToken = default)
    {
        var rows = await Db.QueryAsync<dynamic>(
            @"SELECT l.Pid, l.TicketId, l.ArticleId, l.CreatedById, l.CreatedAt,
                     t.Title AS TicketTitle, t.Status AS TicketStatus
              FROM TicketKnowledgeLink l
              JOIN Ticket t ON t.Pid = l.TicketId
              WHERE l.ArticleId = @Id
              ORDER BY l.CreatedAt DESC",
            new { Id = articleId },
            cancellationToken);

        return rows.Select(row => new TicketKnowledgeLink
        {
            Pid = Convert.ToInt32(row.pid),
            TicketId = Convert.ToInt32(row.ticketid),
            ArticleId = Convert.ToInt32(row.articleid),
            CreatedById = Convert.ToString(row.createdbyid) ?? string.Empty,
            CreatedAt = (DateTime)row.createdat,
            TicketTitle = Convert.ToString(row.tickettitle),
            TicketStatus = Convert.ToString(row.ticketstatus)
        }).ToList();
    }

    public async Task<List<KnowledgeArticle>> GetSuggestionsAsync(Ticket ticket, int take, CancellationToken cancellationToken = default)
    {
        var rows = await Db.QueryAsync<dynamic>(
            @"SELECT a.Pid, a.TITLE, a.BODY, a.CATEGORY, a.ISPUBLISHED, a.CREATEDBYID,
                     a.CREATEDAT, a.UPDATEDAT,
                     (SELECT COUNT(*) FROM TicketKnowledgeLink l WHERE l.ARTICLEID = a.Pid) AS LinkedTicketCount
              FROM KnowledgeArticle a
              WHERE a.ISPUBLISHED = TRUE",
            cancellationToken);

        var articles = rows.Select(MapArticle).ToList();
        var query = $"{ticket.Title} {ticket.Description} {ticket.Category}";
        return KnowledgeSearch.Rank(articles, query, take);
    }

    private static KnowledgeArticle MapArticle(dynamic row) => new()
    {
        Pid = Convert.ToInt32(row.pid),
        Title = Convert.ToString(row.title) ?? string.Empty,
        Body = Convert.ToString(row.body) ?? string.Empty,
        Category = Convert.ToString(row.category) ?? string.Empty,
        IsPublished = Convert.ToBoolean(row.ispublished),
        CreatedById = Convert.ToString(row.createdbyid) ?? string.Empty,
        CreatedAt = (DateTime)row.createdat,
        UpdatedAt = (DateTime)row.updatedat,
        LinkedTicketCount = Convert.ToInt32(row.linkedticketcount ?? 0)
    };
}
