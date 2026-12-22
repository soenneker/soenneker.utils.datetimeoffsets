using Soenneker.Extensions.DateTimeOffsets.Months;
using Soenneker.Extensions.DateTimeOffsets.Weeks;
using System;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Soenneker.Utils.DateTimeOffsets;

/// <summary>
/// Represents the date time offsets util.
/// </summary>
public static class DateTimeOffsetsUtil
{
    /// <summary>
    /// Builds a new <see cref="System.DateTimeOffset"/> instance representing a UTC date and time, 
    /// with optional year, month, day, hour, minute, and second parameters. If any of these parameters
    /// are not provided, the current UTC date and time values are used as defaults.
    /// </summary>
    /// <remarks>
    /// The current UTC date and time is used to fill in any parameters not provided. This approach ensures that the method
    /// is efficient by avoiding unnecessary null checks.
    /// </remarks>
    /// <param name="year">The year component of the date and time. Defaults to the current UTC year if null.</param>
    /// <param name="month">The month component of the date and time. Defaults to the current UTC month if null.</param>
    /// <param name="day">The day component of the date and time. Defaults to the current UTC day if null.</param>
    /// <param name="hour">The hour component of the date and time. Defaults to the current UTC hour if null.</param>
    /// <param name="minute">The minute component of the date and time. Defaults to the current UTC minute if null.</param>
    /// <param name="second">The second component of the date and time. Defaults to the current UTC second if null.</param>
    /// <returns>A <see cref="System.DateTimeOffset"/> object set to the specified date and time in UTC.</returns>
    [Pure]
    public static DateTimeOffset CreateUtcDateTimeOffset(int? year = null, int? month = null, int? day = null, int? hour = null, int? minute = null, int? second = null)
    {
        if (year.HasValue && month.HasValue && day.HasValue && hour.HasValue && minute.HasValue && second.HasValue)
            return new DateTimeOffset(year.Value, month.Value, day.Value, hour.Value, minute.Value, second.Value, TimeSpan.Zero);

        DateTimeOffset now = DateTimeOffset.UtcNow;
        if (year is null && month is null && day is null && hour is null && minute is null && second is null)
            return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond));

        return new DateTimeOffset(year ?? now.Year, month ?? now.Month, day ?? now.Day, hour ?? now.Hour, minute ?? now.Minute,
            second ?? now.Second, TimeSpan.Zero);
    }

    /// <summary>
    /// Builds a new <see cref="System.DateTimeOffset"/> instance representing a date and time 
    /// interpreted in a specific time zone, with optional year, month, day, hour, minute, and second parameters.
    /// If any parameter is not provided, the current value in that time zone is used as its default.
    /// </summary>
    /// <remarks>
    /// The supplied components represent wall-clock time in <paramref name="timeZoneInfo"/>. The returned value represents that instant with a zero UTC offset.
    /// </remarks>
    /// <param name="timeZoneInfo">The <see cref="TimeZoneInfo"/> representing the target time zone for the date and time.</param>
    /// <param name="year">The year component, or the current year in the specified time zone.</param>
    /// <param name="month">The month component, or the current month in the specified time zone.</param>
    /// <param name="day">The day component, or the current day in the specified time zone.</param>
    /// <param name="hour">The hour component, or the current hour in the specified time zone.</param>
    /// <param name="minute">The minute component, or the current minute in the specified time zone.</param>
    /// <param name="second">The second component, or the current second in the specified time zone.</param>
    /// <returns>The UTC instant represented by the wall-clock components in <paramref name="timeZoneInfo"/>.</returns>
    [Pure]
    public static DateTimeOffset CreateTzDateTimeOffset(TimeZoneInfo timeZoneInfo, int? year = null, int? month = null, int? day = null, int? hour = null, int? minute = null, int? second = null)
    {
        if (ReferenceEquals(timeZoneInfo, TimeZoneInfo.Utc))
            return CreateUtcDateTimeOffset(year, month, day, hour, minute, second);

        DateTime now = year.HasValue && month.HasValue && day.HasValue && hour.HasValue && minute.HasValue && second.HasValue
            ? default
            : TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZoneInfo);
        var wallTime = new DateTime(year ?? now.Year, month ?? now.Month, day ?? now.Day, hour ?? now.Hour, minute ?? now.Minute,
            second ?? now.Second, DateTimeKind.Unspecified);

        DateTime utcResult = TimeZoneInfo.ConvertTimeToUtc(wallTime, timeZoneInfo);
        return new DateTimeOffset(utcResult, TimeSpan.Zero);
    }

    /// <summary>
    /// Generates a list of weekly date ranges between the specified start and end dates, based on the given time zone.
    /// </summary>
    /// <param name="startAt">The start date and time.</param>
    /// <param name="endAt">The end date and time.</param>
    /// <param name="timeZoneInfo">The time zone to consider for week calculations.</param>
    /// <returns>
    /// A list of tuples, each containing a weekly start and end date within the specified range.
    /// </returns>
    /// <remarks>
    /// The method ensures that each week starts and ends according to the specified time zone's week start.
    /// </remarks>
    [Pure]
    public static List<(DateTimeOffset startAt, DateTimeOffset endAt)> GetWeeklyDateTimeOffsetsBetween(DateTimeOffset startAt, DateTimeOffset endAt, TimeZoneInfo timeZoneInfo)
    {
        const long ticksPerWeek = 7 * TimeSpan.TicksPerDay;
        if (ReferenceEquals(timeZoneInfo, TimeZoneInfo.Utc))
            return GetUtcWeeklyDateTimeOffsetsBetween(startAt, endAt);

        DateTimeOffset startDate = startAt.ToStartOfTzWeek(timeZoneInfo);
        DateTimeOffset nextStart = startDate.ToStartOfNextTzWeek(timeZoneInfo);
        int capacity = endAt < nextStart ? 1 : 2;
        if (endAt > nextStart)
        {
            // Count calendar weeks in local time, including short and long DST weeks.
            long endLocalTicks = TimeZoneInfo.ConvertTimeFromUtc(endAt.UtcDateTime, timeZoneInfo).Ticks;
            // Round the UTC instant of local Monday midnight to its corresponding Monday.
            long firstWeek = (startDate.UtcTicks + ticksPerWeek / 2) / ticksPerWeek;
            capacity = 1 + (int)(endLocalTicks / ticksPerWeek - firstWeek);
        }

        var result = new List<(DateTimeOffset startAt, DateTimeOffset endAt)>(capacity);
        result.Add((startDate, nextStart.AddTicks(-1)));
        while (nextStart <= endAt)
        {
            startDate = nextStart;
            nextStart = startDate.ToStartOfNextTzWeek(timeZoneInfo);
            result.Add((startDate, nextStart.AddTicks(-1)));
        }

        return result;
    }

    /// <summary>
    /// Generates a list of monthly date ranges between the specified start and end dates, based on the given time zone.
    /// </summary>
    /// <param name="startAt">The start date and time.</param>
    /// <param name="endAt">The end date and time.</param>
    /// <param name="timeZoneInfo">The time zone to consider for month calculations.</param>
    /// <returns>
    /// A list of tuples, each containing a monthly start and end date within the specified range.
    /// </returns>
    /// <remarks>
    /// The method ensures that each month starts and ends according to the specified time zone's month start.
    /// </remarks>
    [Pure]
    public static List<(DateTimeOffset startAt, DateTimeOffset endAt)> GetMonthlyDateTimeOffsetsBetween(DateTimeOffset startAt, DateTimeOffset endAt, TimeZoneInfo timeZoneInfo)
    {
        if (ReferenceEquals(timeZoneInfo, TimeZoneInfo.Utc))
            return GetUtcMonthlyDateTimeOffsetsBetween(startAt, endAt);

        DateTimeOffset startDate = startAt.ToStartOfTzMonth(timeZoneInfo);
        DateTimeOffset nextStart = startDate.ToStartOfNextTzMonth(timeZoneInfo);
        int capacity = endAt < nextStart ? 1 : 2;
        if (endAt > nextStart)
        {
            // The midpoint of a full local month is in the same calendar month in UTC.
            var middle = new DateTime((startDate.UtcTicks + nextStart.UtcTicks) / 2, DateTimeKind.Utc);
            DateTime last = endAt.UtcDateTime;
            // Only dates near a month boundary can cross into another month.
            if (last.Day is 1 or >= 28)
                last = TimeZoneInfo.ConvertTimeFromUtc(last, timeZoneInfo);
            capacity = 1 + (last.Year - middle.Year) * 12 + last.Month - middle.Month;
        }

        var result = new List<(DateTimeOffset startAt, DateTimeOffset endAt)>(capacity);
        result.Add((startDate, nextStart.AddTicks(-1)));
        while (nextStart <= endAt)
        {
            startDate = nextStart;
            nextStart = startDate.ToStartOfNextTzMonth(timeZoneInfo);
            result.Add((startDate, nextStart.AddTicks(-1)));
        }

        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static List<(DateTimeOffset startAt, DateTimeOffset endAt)> GetUtcWeeklyDateTimeOffsetsBetween(DateTimeOffset startAt, DateTimeOffset endAt)
    {
        const long ticksPerWeek = 7 * TimeSpan.TicksPerDay;
        // The DateTime epoch is a Monday. Weeks in UTC always have exactly seven days.
        long first = startAt.UtcTicks / ticksPerWeek * ticksPerWeek;
        int count = 1 + (int)(Math.Max(0L, endAt.UtcTicks - first) / ticksPerWeek);
        var weeks = new List<(DateTimeOffset, DateTimeOffset)>(count);
        CollectionsMarshal.SetCount(weeks, count);
        Span<(DateTimeOffset, DateTimeOffset)> ranges = CollectionsMarshal.AsSpan(weeks);
        for (int i = 0; i < ranges.Length; i++, first += ticksPerWeek)
        {
            var start = new DateTimeOffset(new DateTime(first, DateTimeKind.Utc));
            ranges[i] = (start, start.AddTicks(ticksPerWeek - 1));
        }

        return weeks;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static List<(DateTimeOffset startAt, DateTimeOffset endAt)> GetUtcMonthlyDateTimeOffsetsBetween(DateTimeOffset startAt, DateTimeOffset endAt)
    {
        (int year, int month, _) = startAt.UtcDateTime;
        (int lastYear, int lastMonth, _) = endAt.UtcDateTime;
        int count = Math.Max(1, (lastYear - year) * 12 + lastMonth - month + 1);
        var months = new List<(DateTimeOffset, DateTimeOffset)>(count);
        CollectionsMarshal.SetCount(months, count);
        Span<(DateTimeOffset, DateTimeOffset)> ranges = CollectionsMarshal.AsSpan(months);
        var start = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);

        const long day = TimeSpan.TicksPerDay;
        ReadOnlySpan<long> monthTicks = [31 * day, 28 * day, 31 * day, 30 * day, 31 * day, 30 * day,
                                         31 * day, 31 * day, 30 * day, 31 * day, 30 * day, 31 * day];
        for (int i = 0; i < ranges.Length; i++)
        {
            long ticks = monthTicks[month - 1];
            if (month == 2 && DateTime.IsLeapYear(year))
                ticks += day;

            // Preserve AddMonths' exception for December 9999.
            DateTime next = month == 12 && year == 9999 ? start.AddMonths(1) : start.AddTicks(ticks);
            ranges[i] = (start, next.AddTicks(-1));
            start = next;
            if (++month > 12)
            {
                month = 1;
                year++;
            }
        }

        return months;
    }
}
