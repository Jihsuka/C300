using C300.Models;
using C300.Submissions;
using Xunit;

namespace C300.Tests;

public class TicketWorkflowTests
{
    public static TheoryData<TicketStatus, TicketStatus> AllowedTransitions => new()
    {
        { TicketStatus.Submitted, TicketStatus.Open },
        { TicketStatus.Open, TicketStatus.Pending },
        { TicketStatus.Open, TicketStatus.Resolved },
        { TicketStatus.Pending, TicketStatus.Open },
        { TicketStatus.Pending, TicketStatus.Resolved },
        { TicketStatus.Resolved, TicketStatus.Open },
        { TicketStatus.Resolved, TicketStatus.Closed },
        { TicketStatus.Closed, TicketStatus.Open }
    };

    public static TheoryData<TicketStatus, TicketStatus> DisallowedTransitions => new()
    {
        { TicketStatus.Submitted, TicketStatus.Resolved },
        { TicketStatus.Open, TicketStatus.Closed },
        { TicketStatus.Pending, TicketStatus.Closed },
        { TicketStatus.Resolved, TicketStatus.Pending },
        { TicketStatus.Closed, TicketStatus.Pending },
        { TicketStatus.Closed, TicketStatus.Resolved },
        { TicketStatus.Open, TicketStatus.Submitted },
        { TicketStatus.Resolved, TicketStatus.Resolved }
    };

    [Theory]
    [MemberData(nameof(AllowedTransitions))]
    public void Allowed_Transitions_Are_accepted(TicketStatus from, TicketStatus to)
    {
        Assert.True(TicketWorkflow.IsAllowed(from, to));
    }

    [Theory]
    [MemberData(nameof(DisallowedTransitions))]
    public void Disallowed_Transitions_are_rejected(TicketStatus from, TicketStatus to)
    {
        Assert.False(TicketWorkflow.IsAllowed(from, to));
    }

    [Fact]
    public void Resolving_An_Open_Ticket_Records_ResolvedAt_But_Not_ClosedAt()
    {
        var now = new DateTime(2026, 12, 31, 10, 0, 0, DateTimeKind.Utc);

        var (resolvedAt, closedAt) = TicketWorkflow.ApplyTimestamps(
            TicketStatus.Open, TicketStatus.Resolved, now);

        Assert.Equal(now, resolvedAt);
        Assert.Null(closedAt);
    }

    [Fact]
    public void Closing_A_Resolved_Ticket_Keeps_ResolvedAt_And_Adds_ClosedAt()
    {
        var now = new DateTime(2026, 12, 31, 11, 0, 0, DateTimeKind.Utc);
        var previousResolvedAt = now.AddHours(-1);

        var (resolvedAt, closedAt) = TicketWorkflow.ApplyTimestamps(
            TicketStatus.Resolved, TicketStatus.Closed, now, previousResolvedAt);

        Assert.Equal(previousResolvedAt, resolvedAt);
        Assert.Equal(now, closedAt);
    }

    [Fact]
    public void Closing_An_Open_Ticket_Sets_Both_Timestamps()
    {
        var now = new DateTime(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc);

        var (resolvedAt, closedAt) = TicketWorkflow.ApplyTimestamps(
            TicketStatus.Open, TicketStatus.Closed, now);

        Assert.Equal(now, resolvedAt);
        Assert.Equal(now, closedAt);
    }

    [Fact]
    public void Reopening_A_Closed_Ticket_Clears_Both_Timestamps()
    {
        var now = new DateTime(2027, 1, 1, 9, 0, 0, DateTimeKind.Utc);

        var (resolvedAt, closedAt) = TicketWorkflow.ApplyTimestamps(
            TicketStatus.Closed, TicketStatus.Open, now);

        Assert.Null(resolvedAt);
        Assert.Null(closedAt);
    }

    [Fact]
    public void Moving_An_Active_Ticket_To_Pending_Does_Not_Set_Closure_Timestamps()
    {
        var now = new DateTime(2026, 12, 31, 13, 0, 0, DateTimeKind.Utc);

        var (resolvedAt, closedAt) = TicketWorkflow.ApplyTimestamps(
            TicketStatus.Open, TicketStatus.Pending, now);

        Assert.Null(resolvedAt);
        Assert.Null(closedAt);
    }
}