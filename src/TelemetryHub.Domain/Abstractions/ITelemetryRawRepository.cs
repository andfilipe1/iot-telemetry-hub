using TelemetryHub.Domain.Common;
using TelemetryHub.Domain.Telemetry;

namespace TelemetryHub.Domain.Abstractions;

public interface ITelemetryRawRepository
{
    Task AppendAsync(TelemetryPoint telemetryPoint, CancellationToken cancellationToken = default);

    Task<PagedResult<TelemetryPoint>> QueryAsync(TelemetryQueryCriteria criteria, CancellationToken cancellationToken = default);
}

