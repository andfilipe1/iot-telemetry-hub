using TelemetryHub.Domain.Common;

namespace TelemetryHub.Domain.Telemetry;

public sealed record TelemetryQueryCriteria
{
    public required string DeviceId { get; init; }

    public required string Metric { get; init; }

    public TimeRange Range { get; init; } = new TimeRange();

    public Pagination Pagination { get; init; } = Pagination.Default();

    public override string ToString() =>
        $"{DeviceId}/{Metric} @ {Range} | {Pagination}";
}

