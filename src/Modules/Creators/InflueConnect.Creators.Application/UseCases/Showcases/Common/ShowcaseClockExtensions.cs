namespace InflueConnect.Creators.Application.UseCases.Showcases.Common;

internal static class ShowcaseClockExtensions
{
    public static DateTimeOffset GetShowcaseTimestamp(this TimeProvider clock)
    {
        var now = clock.GetUtcNow();
        // Match PostgreSQL's microsecond precision before returning a write response.
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
    }
}
