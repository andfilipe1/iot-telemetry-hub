namespace TelemetryHub.Domain.Aggregates;

public enum RollupGranularity
{
    Hour = 1,
    Day = 2
}

public static class RollupGranularityExtensions
{
    public static TimeSpan ToTimeSpan(this RollupGranularity granularity) =>
        granularity switch
        {
            RollupGranularity.Hour => TimeSpan.FromHours(1),
            RollupGranularity.Day => TimeSpan.FromDays(1),
            _ => throw new ArgumentOutOfRangeException(nameof(granularity), granularity, "Granularidade desconhecida.")
        };
}

