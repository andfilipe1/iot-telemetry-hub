using TelemetryHub.Domain.Common;
using TelemetryHub.Domain.Rules;

namespace TelemetryHub.Domain.Abstractions;

public interface IAlertReadRepository
{
    Task<PagedResult<Alert>> QueryAsync(string deviceId, TimeRange range, Pagination pagination, AlertSeverity? severity = null, CancellationToken cancellationToken = default);
}

