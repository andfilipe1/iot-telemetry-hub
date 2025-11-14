using TelemetryHub.Domain.Rules;

namespace TelemetryHub.Domain.Abstractions;

public interface IThresholdRuleRepository
{
    Task<IReadOnlyCollection<ThresholdRule>> GetEnabledRulesAsync(string deviceId, string metric, CancellationToken cancellationToken = default);
}

