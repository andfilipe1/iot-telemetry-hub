namespace TelemetryHub.Domain.Devices;

public sealed record DeviceFilter
{
    public string? Query { get; init; }

    public DeviceStatus? Status { get; init; }

    public IReadOnlyCollection<string>? Tags { get; init; }
}

