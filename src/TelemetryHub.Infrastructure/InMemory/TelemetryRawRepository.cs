using System.Globalization;
using System.Linq;
using TelemetryHub.Domain.Abstractions;
using TelemetryHub.Domain.Common;
using TelemetryHub.Domain.Telemetry;

namespace TelemetryHub.Infrastructure.InMemory;

public sealed class TelemetryRawRepository : ITelemetryRawRepository
{
    private readonly InMemoryStores _stores;

    public TelemetryRawRepository(InMemoryStores? stores = null)
    {
        _stores = stores ?? InMemoryStores.Default;
    }

    public Task AppendAsync(TelemetryPoint telemetryPoint, CancellationToken cancellationToken = default)
    {
        var key = $"{telemetryPoint.DeviceId}|{telemetryPoint.Metric}|{telemetryPoint.Timestamp.UtcDateTime.ToString("O", CultureInfo.InvariantCulture)}|{telemetryPoint.EventId}";
        _stores.Telemetry.TryAdd(key, telemetryPoint);
        return Task.CompletedTask;
    }

    public Task<PagedResult<TelemetryPoint>> QueryAsync(TelemetryQueryCriteria criteria, CancellationToken cancellationToken = default)
    {
        var items = _stores.Telemetry.Values
            .Where(t => t.DeviceId == criteria.DeviceId && t.Metric == criteria.Metric)
            .Where(t => criteria.Range.Contains(t.Timestamp))
            .OrderBy(t => t.Timestamp)
            .Skip(criteria.Pagination.Offset)
            .Take(criteria.Pagination.PageSize)
            .ToArray();

        var total = _stores.Telemetry.Values
            .LongCount(t => t.DeviceId == criteria.DeviceId
                         && t.Metric == criteria.Metric
                         && criteria.Range.Contains(t.Timestamp));

        return Task.FromResult(new PagedResult<TelemetryPoint>(items, total, criteria.Pagination));
    }
}


