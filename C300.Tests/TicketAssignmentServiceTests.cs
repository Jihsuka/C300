using C300.Models;
using C300.Services;
using Xunit;

namespace C300.Tests;

public class TicketAssignmentServiceTests
{
    [Fact]
    public void Selects_the_least_loaded_available_helpdesk()
    {
        var service = new TicketAssignmentService();
        var candidates = new[]
        {
            new HelpdeskCandidate { UserId = "21019206", OpenTicketCount = 4, IsAvailable = true, IsOnLeave = false },
            new HelpdeskCandidate { UserId = "21041616", OpenTicketCount = 1, IsAvailable = true, IsOnLeave = false }
        };

        var selected = service.SelectHelpdesk(candidates);

        Assert.Equal("21041616", selected);
    }

    [Fact]
    public void Skips_helpdesk_members_on_active_leave()
    {
        var service = new TicketAssignmentService();
        var candidates = new[]
        {
            new HelpdeskCandidate { UserId = "21019206", OpenTicketCount = 0, IsAvailable = true, IsOnLeave = true },
            new HelpdeskCandidate { UserId = "21041616", OpenTicketCount = 3, IsAvailable = true, IsOnLeave = false }
        };

        var selected = service.SelectHelpdesk(candidates);

        Assert.Equal("21041616", selected);
    }

    [Fact]
    public void Skips_unavailable_helpdesk_members()
    {
        var service = new TicketAssignmentService();
        var candidates = new[]
        {
            new HelpdeskCandidate { UserId = "21019206", OpenTicketCount = 0, IsAvailable = false, IsOnLeave = false },
            new HelpdeskCandidate { UserId = "21041616", OpenTicketCount = 5, IsAvailable = true, IsOnLeave = false }
        };

        var selected = service.SelectHelpdesk(candidates);

        Assert.Equal("21041616", selected);
    }

    [Fact]
    public void Breaks_load_ties_by_user_id()
    {
        var service = new TicketAssignmentService();
        var candidates = new[]
        {
            new HelpdeskCandidate { UserId = "21019206", OpenTicketCount = 2, IsAvailable = true, IsOnLeave = false },
            new HelpdeskCandidate { UserId = "21041616", OpenTicketCount = 2, IsAvailable = true, IsOnLeave = false }
        };

        var selected = service.SelectHelpdesk(candidates);

        Assert.Equal("21019206", selected);
    }

    [Fact]
    public void Returns_null_when_no_eligible_helpdesk_exists()
    {
        var service = new TicketAssignmentService();
        var candidates = new[]
        {
            new HelpdeskCandidate { UserId = "21019206", OpenTicketCount = 0, IsAvailable = false, IsOnLeave = false },
            new HelpdeskCandidate { UserId = "21041616", OpenTicketCount = 1, IsAvailable = true, IsOnLeave = true }
        };

        Assert.Null(service.SelectHelpdesk(candidates));
    }

    [Fact]
    public void Returns_null_for_an_empty_candidate_list()
    {
        var service = new TicketAssignmentService();

        Assert.Null(service.SelectHelpdesk(Array.Empty<HelpdeskCandidate>()));
    }
}