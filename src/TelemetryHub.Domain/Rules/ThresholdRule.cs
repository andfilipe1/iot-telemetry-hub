namespace TelemetryHub.Domain.Rules;

public sealed record ThresholdRule(
    string Id,
    string DeviceId,
    string Metric,
    double Threshold,
    ThresholdRuleOperator Operator,
    AlertSeverity Severity,
    bool Enabled);

public enum ThresholdRuleOperator
{
    GreaterThanOrEqual = 1,
    LessThanOrEqual = 2
}

