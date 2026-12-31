using C300.Models;
using C300.Services;

namespace C300.Tests;

public class TicketAssignmentServiceTests
{
    private static HelpdeskCandidate Candidate(string id, int load, bool available = true, bool onLeave = false) => new()
    {
        UserId = id,
        DisplayName = id,
        OpenTicketCount = load,
        IsAvailable = available,
        IsOnLeave = onLeave
    };

    [Fact]
    public void SelectHelpdesk_PrefersActiveRoutingRuleBeforeLoad()
    {
        var service = new TicketAssignmentService();
        var candidates = new[]
        {
            Candidate("21019206", 6),
            Candidate("21041616", 0)
        };
        var rules = new[]
        {
            new RoutingRule { Category = "Hardware", HelpdeskId = "21019206" }
        };

        var selected = service.SelectHelpdesk(candidates, rules, "Hardware", "High");

        Assert.Equal("21019206", selected);
    }

    [Fact]
    public void SelectHelpdesk_FallsBackToLeastLoaded_WhenRuleHelpDeskUnavailable()
    {
        var service = new TicketAssignmentService();
        var candidates = new[]
        {
            Candidate("21019206", 0, available: false),
            Candidate("21041616", 3)
        };
        var rules = new[]
        {
            new RoutingRule { Category = "Hardware", HelpdeskId = "21019206" }
        };

        var selected = service.SelectHelpdesk(candidates, rules, "Hardware", "High");

        Assert.Equal("21041616", selected);
    }

    [Fact]
    public void SelectHelpdesk_WithoutRules_SelectsLeastLoadedThenId()
    {
        var service = new TicketAssignmentService();
        var candidates = new[]
        {
            Candidate("21041616", 4),
            Candidate("21019206", 4),
            Candidate("21099999", 2)
        };

        var selected = service.SelectHelpdesk(candidates, null, null, null);

        Assert.Equal("21099999", selected);
    }
}