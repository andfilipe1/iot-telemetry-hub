namespace TelemetryHub.Domain.Rules;

public sealed record Alert(
    Guid Id,
    string DeviceId,
    string Metric,
    string RuleId,
    AlertSeverity Severity,
    string Message,
    DateTimeOffset TriggeredAt);

