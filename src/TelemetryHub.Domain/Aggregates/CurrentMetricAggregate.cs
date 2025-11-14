namespace TelemetryHub.Domain.Aggregates;

public sealed record CurrentMetricAggregate(
    string DeviceId,
    string Metric,
    DateTimeOffset LastUpdatedAt,
    double Value,
    long SampleCount);

