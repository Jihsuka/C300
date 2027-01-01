using C300.Models;
using C300.Submissions;
using C300.Utils;

namespace C300.Repos;

public class KnowledgeArticleRepository
{
    public async Task<List<KnowledgeArticle>> GetPublishedAsync(string? search, string? category, CancellationToken cancellationToken = default)
    {
        var sql = @"SELECT a.Pid, a.TITLE, a.BODY, a.CATEGORY, a.ISPUBLISHED, a.CREATEDBYID,
                           a.CREATEDAT, a.UPDATEDAT, a.EXPIRESON, u.EMAIL AS CreatedByEmail,
                           (SELECT COUNT(*) FROM TicketKnowledgeLink l WHERE l.ARTICLEID = a.Pid) AS LinkedTicketCount
                    FROM KnowledgeArticle a
                    LEFT JOIN ITuser u ON u.userid = a.CREATEDBYID
                    WHERE a.ISPUBLISHED = TRUE
                      AND (a.EXPIRESON IS NULL OR a.EXPIRESON > NOW())";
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
                     a.CREATEDAT, a.UPDATEDAT, a.EXPIRESON, u.EMAIL AS CreatedByEmail,
                     (SELECT COUNT(*) FROM TicketKnowledgeLink l WHERE l.ARTICLEID = a.Pid) AS LinkedTicketCount
              FROM KnowledgeArticle a
              LEFT JOIN ITuser u ON u.userid = a.CREATEDBYID
              WHERE a.Pid = @Id AND (a.ISPUBLISHED = TRUE OR @IncludeUnpublished)",
            new { Id = id, IncludeUnpublished = includeUnpublished },
            cancellationToken);

        return row is null ? null : MapArticle(row);
    }

    public async Task<int?> CreateAsync(KnowledgeArticle article, CancellationToken cancellationToken = default)
    {
        var expires = article.ExpiresOn ?? article.CreatedAt.AddYears(2);
        var sql = @"INSERT INTO public.KnowledgeArticle
                (TITLE, BODY, CATEGORY, ISPUBLISHED, CREATEDBYID, CREATEDAT, UPDATEDAT, EXPIRESON)
              VALUES
                (@Title, @Body, @Category, @IsPublished, @CreatedById, @CreatedAt, @UpdatedAt, @ExpiresOn)
              RETURNING Pid";
        return await Db.ExecuteScalarAsync<int>(
            sql,
            new
            {
                article.Title,
                article.Body,
                article.Category,
                article.IsPublished,
                article.CreatedById,
                article.CreatedAt,
                article.UpdatedAt,
                ExpiresOn = expires
            },
            cancellationToken);
    }

    public async Task<bool> UpdateAsync(KnowledgeArticle article, CancellationToken cancellationToken = default)
    {
        var expires = article.ExpiresOn ?? article.CreatedAt.AddYears(2);
        return await Db.ExecuteAsync(
            @"UPDATE KnowledgeArticle
              SET TITLE = @Title, BODY = @Body, CATEGORY = @Category,
                  ISPUBLISHED = @IsPublished, EXPIRESON = @ExpiresOn, UPDATEDAT = @UpdatedAt
              WHERE Pid = @Pid",
            new
            {
                article.Title,
                article.Body,
                article.Category,
                article.IsPublished,
                ExpiresOn = expires,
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
                     a.CREATEDAT, a.UPDATEDAT, a.EXPIRESON, u.EMAIL AS CreatedByEmail,
                     (SELECT COUNT(*) FROM TicketKnowledgeLink l WHERE l.ARTICLEID = a.Pid) AS LinkedTicketCount
              FROM KnowledgeArticle a
              LEFT JOIN ITuser u ON u.userid = a.CREATEDBYID
              WHERE a.ISPUBLISHED = TRUE
                AND (a.EXPIRESON IS NULL OR a.EXPIRESON > NOW())",
            cancellationToken);

        var articles = rows.Select(MapArticle).ToList();
        var query = $"{ticket.Title} {ticket.Description} {ticket.Category}";
        return KnowledgeSearch.Rank(articles, query, take);
    }

    public async Task LogSearchAsync(string? query, int resultCount, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query)) return;
        await Db.ExecuteAsync(
            @"INSERT INTO KnowledgeSearchLog (Query, ResultCount, SearchedAt)
              VALUES (@Query, @ResultCount, NOW())",
            new { Query = query.Trim(), ResultCount = resultCount },
            cancellationToken);
    }

    public async Task<List<KnowledgeSearchTrend>> GetSearchTrendsAsync(CancellationToken cancellationToken = default)
    {
        var rows = await Db.QueryAsync<dynamic>(
            @"SELECT Query, COUNT(*)::int AS SearchCount
              FROM KnowledgeSearchLog
              GROUP BY Query
              ORDER BY SearchCount DESC, Query
              LIMIT 10",
            new { },
            cancellationToken);
        return rows.Select(row => new KnowledgeSearchTrend
        {
            Query = Convert.ToString(row.query) ?? string.Empty,
            Count = Convert.ToInt32(row.searchcount)
        }).ToList();
    }

    public async Task<List<KnowledgeSearchTrend>> GetNoResultSearchesAsync(CancellationToken cancellationToken = default)
    {
        var rows = await Db.QueryAsync<dynamic>(
            @"SELECT Query, COUNT(*)::int AS SearchCount
              FROM KnowledgeSearchLog
              WHERE ResultCount = 0
              GROUP BY Query
              ORDER BY SearchCount DESC, Query
              LIMIT 10",
            new { },
            cancellationToken);
        return rows.Select(row => new KnowledgeSearchTrend
        {
            Query = Convert.ToString(row.query) ?? string.Empty,
            Count = Convert.ToInt32(row.searchcount)
        }).ToList();
    }

    public async Task<List<KnowledgeFeedback>> GetFeedbackAsync(int articleId, CancellationToken cancellationToken = default)
    {
        var rows = await Db.QueryAsync<dynamic>(
            @"SELECT Id, ArticleId, TicketId, Rating, Comment, CreatedAt
              FROM KnowledgeFeedback
              WHERE ArticleId = @Id
              ORDER BY CreatedAt DESC",
            new { Id = articleId },
            cancellationToken);

        return rows.Select(row => new KnowledgeFeedback
        {
            Pid = Convert.ToInt32(row.id),
            ArticleId = Convert.ToInt32(row.articleid),
            TicketId = row.ticketid is null or DBNull ? null : Convert.ToInt32(row.ticketid),
            Rating = Convert.ToInt32(row.rating),
            Comment = Convert.ToString(row.comment),
            CreatedAt = (DateTime)row.createdat
        }).ToList();
    }

    public async Task<bool> AddFeedbackAsync(KnowledgeFeedback feedback, CancellationToken cancellationToken = default)
    {
        return await Db.ExecuteAsync(
            @"INSERT INTO KnowledgeFeedback (ArticleId, TicketId, Rating, Comment, CreatedAt)
              VALUES (@ArticleId, @TicketId, @Rating, @Comment, @CreatedAt)",
            new
            {
                ArticleId = feedback.ArticleId,
                TicketId = feedback.TicketId,
                Rating = feedback.Rating,
                Comment = feedback.Comment,
                CreatedAt = feedback.CreatedAt
            },
            cancellationToken) == 1;
    }

    private static KnowledgeArticle MapArticle(dynamic row) => new()
    {
        Pid = Convert.ToInt32(row.pid),
        Title = Convert.ToString(row.title) ?? string.Empty,
        Body = Convert.ToString(row.body) ?? string.Empty,
        Category = Convert.ToString(row.category) ?? string.Empty,
        IsPublished = Convert.ToBoolean(row.ispublished),
        CreatedById = Convert.ToString(row.createdbyid) ?? string.Empty,
        CreatedByEmail = Convert.ToString(row.createdbyemail),
        CreatedAt = (DateTime)row.createdat,
        UpdatedAt = (DateTime)row.updatedat,
        ExpiresOn = row.expireson is null or DBNull ? null : (DateTime)row.expireson,
        LinkedTicketCount = Convert.ToInt32(row.linkedticketcount ?? 0)
    };
}
