using C300.Models;
using C300.Submissions;
using C300.Utils;
using Xunit;

namespace C300.Tests;

public class SlaCalculatorTests
{
    private static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;
    private static readonly TimeSpan WorkStart = TimeSpan.FromHours(9);
    private static readonly TimeSpan WorkEnd = TimeSpan.FromHours(17);

    [Fact]
    public void AddBusinessMinutes_StopsAtEndOfDay_AndContinuesNextDay()
    {
        var start = new DateTime(2026, 12, 31, 16, 0, 0, DateTimeKind.Utc);

        var due = SlaCalculator.AddBusinessMinutes(start, 120, Utc, WorkStart, WorkEnd, new HashSet<DateOnly>());

        Assert.Equal(new DateTime(2027, 1, 1, 10, 0, 0, DateTimeKind.Utc), due);
    }

    [Fact]
    public void AddBusinessMinutes_SkipsWeekends()
    {
        var start = new DateTime(2026, 12, 31, 16, 0, 0, DateTimeKind.Utc); // Thursday

        var due = SlaCalculator.AddBusinessMinutes(start, 600, Utc, WorkStart, WorkEnd, new HashSet<DateOnly>());

        Assert.Equal(new DateTime(2027, 1, 4, 10, 0, 0, DateTimeKind.Utc), due);
    }

    [Fact]
    public void AddBusinessMinutes_SkipsHolidays()
    {
        var start = new DateTime(2026, 12, 31, 16, 0, 0, DateTimeKind.Utc); // Thursday
        var closed = new HashSet<DateOnly> { new(2027, 1, 1) }; // Friday holiday

        var due = SlaCalculator.AddBusinessMinutes(start, 600, Utc, WorkStart, WorkEnd, closed);

        Assert.Equal(new DateTime(2027, 1, 5, 10, 0, 0, DateTimeKind.Utc), due);
    }

    [Fact]
    public void AddBusinessMinutes_HandlesPartialMinuteAtClose()
    {
        var start = new DateTime(2026, 12, 31, 15, 22, 9, DateTimeKind.Utc);

        var due = SlaCalculator.AddBusinessMinutes(start, 120, Utc, WorkStart, WorkEnd, new HashSet<DateOnly>());

        Assert.Equal(new DateTime(2027, 1, 1, 9, 22, 9, DateTimeKind.Utc), due);
    }

    [Fact]
    public void AddBusinessMinutes_FillsAnFullBusinessDay_ExactlyAtClose()
    {
        var start = new DateTime(2027, 1, 4, 9, 0, 0, DateTimeKind.Utc);

        var due = SlaCalculator.AddBusinessMinutes(start, 480, Utc, WorkStart, WorkEnd, new HashSet<DateOnly>());

        Assert.Equal(new DateTime(2027, 1, 4, 17, 0, 0, DateTimeKind.Utc), due);
    }

    [Fact]
    public void SelectPolicy_PrefersExactCategoryThenPriorityDefault()
    {
        var policies = new List<SlaPolicy>
        {
            new() { Pid = 1, Priority = ThreatLevel.High, Category = null, ResponseMinutes = 240, ResolutionMinutes = 480 },
            new() { Pid = 2, Priority = ThreatLevel.High, Category = "Hardware", ResponseMinutes = 120, ResolutionMinutes = 240 },
            new() { Pid = 3, Priority = ThreatLevel.Low, Category = "Hardware", ResponseMinutes = 1440, ResolutionMinutes = 2880 }
        };

        var hardware = SlaCalculator.SelectPolicy(policies, ThreatLevel.High, "Hardware");
        var account = SlaCalculator.SelectPolicy(policies, ThreatLevel.High, "Account");
        var lowHardware = SlaCalculator.SelectPolicy(policies, ThreatLevel.Low, "Hardware");

        Assert.Equal(2, hardware!.Pid);
        Assert.Equal(1, account!.Pid);
        Assert.Equal(3, lowHardware!.Pid);
    }

    [Fact]
    public void SelectPolicy_ReturnsNullWhenNoPriorityPolicyExists()
    {
        Assert.Null(SlaCalculator.SelectPolicy(Array.Empty<SlaPolicy>(), ThreatLevel.Critical, null));
    }
}