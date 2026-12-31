using C300.Submissions;
using C300.Utils;
using Xunit;

namespace C300.Tests;

public class TicketSlaTests
{
    private static readonly DateTime SubmittedAt = new(2026, 12, 31, 9, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(ThreatLevel.Critical, 1)]
    [InlineData(ThreatLevel.High, 4)]
    [InlineData(ThreatLevel.Medium, 8)]
    [InlineData(ThreatLevel.Low, 24)]
    public void Due_time_reflects_priority_target(ThreatLevel priority, int hours)
    {
        Assert.Equal(SubmittedAt.AddHours(hours), TicketSla.GetDueAt(SubmittedAt, priority));
    }

    [Fact]
    public void Is_breached_after_due()
    {
        var due = TicketSla.GetDueAt(SubmittedAt, ThreatLevel.High);

        Assert.True(TicketSla.IsBreached(SubmittedAt, ThreatLevel.High, due.AddSeconds(1)));
    }

    [Fact]
    public void Is_not_breached_before_due()
    {
        var due = TicketSla.GetDueAt(SubmittedAt, ThreatLevel.High);

        Assert.False(TicketSla.IsBreached(SubmittedAt, ThreatLevel.High, due.AddSeconds(-1)));
    }
}