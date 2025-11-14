using TelemetryHub.Domain.Rules;
using TelemetryHub.Domain.Telemetry;

namespace TelemetryHub.Domain.Abstractions;

public interface IRuleEvaluator
{
    Task<IReadOnlyCollection<Alert>> EvaluateAsync(TelemetryPoint telemetryPoint, CancellationToken cancellationToken = default);
}

