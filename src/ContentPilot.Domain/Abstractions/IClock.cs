namespace ContentPilot.Domain.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
    DateOnly TodayInZone(TimeZoneInfo zone);
}
