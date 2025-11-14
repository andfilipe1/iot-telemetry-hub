using System.Globalization;
using System.Linq;
using TelemetryHub.Domain.Abstractions;
using TelemetryHub.Domain.Aggregates;

namespace TelemetryHub.Infrastructure.InMemory;

public sealed class TelemetryAggregateRepository : ITelemetryAggregateRepository
{
    public Task<CurrentMetricAggregate?> GetCurrentAsync(string deviceId, string metric, CancellationToken cancellationToken = default)
    {
        var key = $"{deviceId}|{metric}";
        InMemoryStores.Default.Current.TryGetValue(key, out var aggregate);
        return Task.FromResult(aggregate);
    }

    public Task<IReadOnlyCollection<CurrentMetricAggregate>> GetCurrentForDeviceAsync(string deviceId, CancellationToken cancellationToken = default)
    {
        var items = InMemoryStores.Default.Current.Values
            .Where(a => a.DeviceId == deviceId)
            .OrderBy(a => a.Metric)
            .ToArray();
        return Task.FromResult<IReadOnlyCollection<CurrentMetricAggregate>>(items);
    }

    public Task<IReadOnlyCollection<TelemetryRollupBucket>> GetRollupAsync(string deviceId, string metric, DateTimeOffset start, DateTimeOffset end, RollupGranularity granularity, CancellationToken cancellationToken = default)
    {
        var items = InMemoryStores.Default.Rollups.Values
            .Where(b => b.DeviceId == deviceId && b.Metric == metric && b.Granularity == granularity)
            .Where(b => b.BucketStart >= start && b.BucketStart < end)
            .OrderBy(b => b.BucketStart)
            .ToArray();
        return Task.FromResult<IReadOnlyCollection<TelemetryRollupBucket>>(items);
    }

    public Task UpsertCurrentAsync(CurrentMetricAggregate aggregate, CancellationToken cancellationToken = default)
    {
        var key = $"{aggregate.DeviceId}|{aggregate.Metric}";
        InMemoryStores.Default.Current.AddOrUpdate(key, aggregate, (_, __) => aggregate);
        return Task.CompletedTask;
    }

    public Task UpsertRollupAsync(TelemetryRollupBucket bucket, CancellationToken cancellationToken = default)
    {
        var key = $"{bucket.DeviceId}|{bucket.Metric}|{bucket.BucketStart.UtcDateTime.ToString("O", CultureInfo.InvariantCulture)}|{bucket.Granularity}";
        InMemoryStores.Default.Rollups.AddOrUpdate(key, bucket, (_, __) => bucket);
        return Task.CompletedTask;
    }
}


