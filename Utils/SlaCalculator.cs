using C300.Models;
using C300.Submissions;

namespace C300.Utils;

/// <summary>
/// Adds a duration using business hours, skipping weekends/closed calendar dates.
/// All input/output timestamps are UTC; the calendar is evaluated in the supplied zone.
/// </summary>
public static class SlaCalculator
{
    public static DateTime AddBusinessMinutes(
        DateTime startUtc,
        int minutes,
        TimeZoneInfo zone,
        TimeSpan workStart,
        TimeSpan workEnd,
        IReadOnlySet<DateOnly> closedDates)
    {
        if (minutes <= 0) return startUtc;
        if (workEnd <= workStart)
            throw new ArgumentException("Work end must be after work start.", nameof(workEnd));

        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(startUtc, DateTimeKind.Utc), zone);
        double remaining = minutes;

        while (remaining > 0)
        {
            if (!IsBusinessDay(local, closedDates))
            {
                local = NextBusinessDayStart(local, workStart, closedDates);
                continue;
            }

            if (local.TimeOfDay < workStart)
            {
                local = local.Date + workStart;
                continue;
            }

            if (local.TimeOfDay >= workEnd)
            {
                local = NextBusinessDayStart(local, workStart, closedDates);
                continue;
            }

            var available = (workEnd - local.TimeOfDay).TotalMinutes;
            if (available <= 0)
            {
                local = NextBusinessDayStart(local, workStart, closedDates);
                continue;
            }

            var take = Math.Min(remaining, available);
            local = local.AddMinutes(take);
            remaining -= take;
        }

        var roundedTicks = (long)Math.Round(local.Ticks / (double)TimeSpan.TicksPerSecond, MidpointRounding.AwayFromZero) * TimeSpan.TicksPerSecond;
        var toSecond = new DateTime(roundedTicks, DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(toSecond, zone);
    }

    public static SlaPolicy? SelectPolicy(
        IEnumerable<SlaPolicy>? policies,
        ThreatLevel priority,
        string? category)
    {
        if (policies is null) return null;

        return policies
            .FirstOrDefault(policy => policy.IsActive
                && policy.Priority == priority
                && string.Equals(policy.Category, category, StringComparison.OrdinalIgnoreCase))
            ?? policies.FirstOrDefault(policy => policy.IsActive
                && policy.Priority == priority
                && policy.Category is null);
    }

    private static bool IsBusinessDay(DateTime local, IReadOnlySet<DateOnly> closedDates) =>
        local.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)
        && !closedDates.Contains(DateOnly.FromDateTime(local));

    private static DateTime NextBusinessDayStart(
        DateTime local,
        TimeSpan workStart,
        IReadOnlySet<DateOnly> closedDates)
    {
        var date = DateOnly.FromDateTime(local).AddDays(1);
        while (!IsBusinessDay(date.ToDateTime(TimeOnly.MinValue), closedDates))
            date = date.AddDays(1);

        return date.ToDateTime(TimeOnly.FromTimeSpan(workStart));
    }
}