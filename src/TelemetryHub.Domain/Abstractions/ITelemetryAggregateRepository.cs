using TelemetryHub.Domain.Aggregates;

namespace TelemetryHub.Domain.Abstractions;

public interface ITelemetryAggregateRepository
{
    Task<CurrentMetricAggregate?> GetCurrentAsync(string deviceId, string metric, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<CurrentMetricAggregate>> GetCurrentForDeviceAsync(string deviceId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<TelemetryRollupBucket>> GetRollupAsync(
        string deviceId,
        string metric,
        DateTimeOffset start,
        DateTimeOffset end,
        RollupGranularity granularity,
        CancellationToken cancellationToken = default);

    Task UpsertCurrentAsync(CurrentMetricAggregate aggregate, CancellationToken cancellationToken = default);

    Task UpsertRollupAsync(TelemetryRollupBucket bucket, CancellationToken cancellationToken = default);
}

