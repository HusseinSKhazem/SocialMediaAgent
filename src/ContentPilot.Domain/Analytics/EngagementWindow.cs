namespace ContentPilot.Domain.Analytics;

public sealed record EngagementWindow(
    DayOfWeek Day,
    int HourOfDayLocal,
    double EngagementScore)
{
    public static EngagementWindow Default { get; } = new(DayOfWeek.Wednesday, 18, 0);
}
