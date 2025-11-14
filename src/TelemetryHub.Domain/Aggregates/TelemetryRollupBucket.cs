namespace TelemetryHub.Domain.Aggregates;

public sealed record TelemetryRollupBucket(
    string DeviceId,
    string Metric,
    DateTimeOffset BucketStart,
    DateTimeOffset BucketEnd,
    RollupGranularity Granularity,
    long Count,
    double Min,
    double Max,
    double Sum)
{
    public double Average => Count == 0 ? 0d : Sum / Count;
}

