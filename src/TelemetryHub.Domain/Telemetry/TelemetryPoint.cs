using System.Collections.ObjectModel;
using System.Linq;

namespace TelemetryHub.Domain.Telemetry;

public sealed class TelemetryPoint
{
    private TelemetryPoint(
        string eventId,
        string deviceId,
        string metric,
        DateTimeOffset timestamp,
        double value,
        IReadOnlyDictionary<string, string>? metadata)
    {
        EventId = eventId;
        DeviceId = deviceId;
        Metric = metric;
        Timestamp = timestamp;
        Value = value;
        Metadata = metadata;
    }

    public string EventId { get; }

    public string DeviceId { get; }

    public string Metric { get; }

    public DateTimeOffset Timestamp { get; }

    public double Value { get; }

    public IReadOnlyDictionary<string, string>? Metadata { get; }

    public static TelemetryPoint Create(
        string eventId,
        string deviceId,
        string metric,
        DateTimeOffset timestamp,
        double value,
        IReadOnlyDictionary<string, string>? metadata = null)
    {
        if (string.IsNullOrWhiteSpace(eventId))
        {
            throw new ArgumentException("EventId não pode ser vazio.", nameof(eventId));
        }

        if (string.IsNullOrWhiteSpace(deviceId))
        {
            throw new ArgumentException("DeviceId não pode ser vazio.", nameof(deviceId));
        }

        if (string.IsNullOrWhiteSpace(metric))
        {
            throw new ArgumentException("Metric não pode ser vazio.", nameof(metric));
        }

        var trimmedEventId = eventId.Trim();
        var trimmedDeviceId = deviceId.Trim();
        var trimmedMetric = metric.Trim().ToLowerInvariant();
        var normalizedMetadata = NormalizeMetadata(metadata);

        return new TelemetryPoint(
            trimmedEventId,
            trimmedDeviceId,
            trimmedMetric,
            timestamp,
            value,
            normalizedMetadata);
    }

    private static IReadOnlyDictionary<string, string>? NormalizeMetadata(IReadOnlyDictionary<string, string>? metadata)
    {
        if (metadata is null)
        {
            return null;
        }

        if (metadata is ReadOnlyDictionary<string, string> readOnly)
        {
            return readOnly;
        }

        return new ReadOnlyDictionary<string, string>(metadata.ToDictionary(static pair => pair.Key, static pair => pair.Value));
    }

    public override string ToString() =>
        $"{Timestamp:O} | {DeviceId}/{Metric} = {Value}";
}

