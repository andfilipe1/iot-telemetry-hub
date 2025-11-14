using System.Linq;
using TelemetryHub.Domain.Abstractions;
using TelemetryHub.Domain.Common;
using TelemetryHub.Domain.Rules;

namespace TelemetryHub.Infrastructure.InMemory;

public sealed class AlertReadRepository : IAlertReadRepository
{
    public Task<PagedResult<Alert>> QueryAsync(string deviceId, TimeRange range, Pagination pagination, AlertSeverity? severity = null, CancellationToken cancellationToken = default)
    {
        var query = InMemoryStores.Default.Alerts.Values
            .Where(a => a.DeviceId == deviceId)
            .Where(a => range.Contains(a.TriggeredAt));

        if (severity.HasValue)
        {
            query = query.Where(a => a.Severity == severity.Value);
        }

        var total = query.LongCount();
        var items = query
            .OrderBy(a => a.TriggeredAt)
            .Skip(pagination.Offset)
            .Take(pagination.PageSize)
            .ToArray();

        return Task.FromResult(new PagedResult<Alert>(items, total, pagination));
    }
}


