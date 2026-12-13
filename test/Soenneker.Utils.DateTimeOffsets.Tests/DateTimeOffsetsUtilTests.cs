
namespace Soenneker.Utils.DateTimeOffsets.Tests;

public sealed class DateTimeOffsetsUtilTests
{
    [Test]
    public void Defaults_use_utc_at_whole_second_precision()
    {
        System.DateTimeOffset start = System.DateTimeOffset.UtcNow.AddSeconds(-1);
        System.DateTimeOffset now = DateTimeOffsetsUtil.CreateUtcDateTimeOffset();
        if (now.Offset != System.TimeSpan.Zero || now.Ticks % System.TimeSpan.TicksPerSecond != 0 ||
            now < start || now > System.DateTimeOffset.UtcNow)
            throw new System.InvalidOperationException("Expected the current UTC second.");

        if (DateTimeOffsetsUtil.CreateUtcDateTimeOffset(second: 42).Second != 42)
            throw new System.InvalidOperationException("The specified second must override the clock.");
    }

    [Test]
    [Arguments(1, 17)]
    [Arguments(7, 16)]
    public void Fully_specified_time_uses_the_target_dates_offset(int month, int utcHour)
    {
        System.TimeZoneInfo zone = System.TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        System.DateTimeOffset result = DateTimeOffsetsUtil.CreateTzDateTimeOffset(zone, 2024, month, 15, 12, 0, 0);
        if (result != DateTimeOffsetsUtil.CreateUtcDateTimeOffset(2024, month, 15, utcHour, 0, 0))
            throw new System.InvalidOperationException("Incorrect UTC conversion.");
    }
}
