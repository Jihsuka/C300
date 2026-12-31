using C300.Models;
using System.Text.RegularExpressions;

namespace C300.Submissions;

public static class KnowledgeSearch
{
    public static List<KnowledgeArticle> Rank(IEnumerable<KnowledgeArticle> articles, string query, int take)
    {
        var terms = Regex.Matches(query.ToLowerInvariant(), @"[\p{L}\p{N}]+")
            .Select(match => match.Value)
            .Distinct()
            .ToList();
        if (terms.Count == 0) return articles.Take(take).ToList();

        return articles
            .Select(article => new
            {
                Article = article,
                Score = Score(article, terms)
            })
            .OrderByDescending(item => item.Score)
            .ThenByDescending(item => item.Article.LinkedTicketCount)
            .Take(take)
            .Select(item => item.Article)
            .ToList();
    }

    private static int Score(KnowledgeArticle article, IReadOnlyList<string> terms)
    {
        var title = article.Title.ToLowerInvariant();
        var category = article.Category.ToLowerInvariant();
        var body = article.Body.ToLowerInvariant();
        var score = 0;

        foreach (var term in terms)
        {
            if (title.Contains(term, StringComparison.Ordinal)) score += 3;
            if (category.Contains(term, StringComparison.Ordinal)) score += 2;
            if (body.Contains(term, StringComparison.Ordinal)) score += 1;
        }

        return score;
    }
}
