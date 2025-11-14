using TelemetryHub.Domain.Telemetry;

namespace TelemetryHub.Domain.Abstractions;

public interface ITelemetryIngressQueue
{
    Task PublishAsync(TelemetryPoint telemetryPoint, CancellationToken cancellationToken = default);
}

