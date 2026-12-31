using C300.Models;
using C300.Submissions;

namespace C300.Tests;

public class KnowledgeSearchTests
{
    private static KnowledgeArticle Article(string title, string body, string category, int links = 0) => new()
    {
        Pid = links,
        Title = title,
        Body = body,
        Category = category,
        LinkedTicketCount = links
    };

    [Fact]
    public void Rank_PrefersTitleMatchesOverBodyMatches()
    {
        var articles = new[]
        {
            Article("Printer offline on the 3rd floor", "A general note about printing.", "Hardware"),
            Article("Network troubleshooting", "Printer issues can start with the network path.", "Network")
        };

        var result = KnowledgeSearch.Rank(articles, "printer", 5);

        Assert.Equal("Printer offline on the 3rd floor", result[0].Title);
    }

    [Fact]
    public void Rank_RespectsTakeAndKeepsUnmatchedResultsLast()
    {
        var articles = new[]
        {
            Article("Unrelated article", "Nothing useful here.", "Other"),
            Article("WiFi certificate expired", "Remote users cannot connect.", "Network"),
            Article("Password reset guide", "Reset a forgotten account password.", "AccountAccess")
        };

        var result = KnowledgeSearch.Rank(articles, "password reset", 2);

        Assert.Equal(2, result.Count);
        Assert.Equal("Password reset guide", result[0].Title);
    }

    [Fact]
    public void Rank_EmptyQueryReturnsFirstNTake()
    {
        var articles = new[]
        {
            Article("One", "Body", "Cat"),
            Article("Two", "Body", "Cat")
        };

        var result = KnowledgeSearch.Rank(articles, "   ", 1);

        Assert.Single(result);
        Assert.Equal("One", result[0].Title);
    }
}