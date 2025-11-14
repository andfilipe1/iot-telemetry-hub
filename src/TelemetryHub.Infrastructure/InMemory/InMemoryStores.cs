using System.Collections.Concurrent;
using TelemetryHub.Domain.Aggregates;
using TelemetryHub.Domain.Devices;
using TelemetryHub.Domain.Rules;
using TelemetryHub.Domain.Telemetry;

namespace TelemetryHub.Infrastructure.InMemory;

public class InMemoryStores
{
    public static readonly InMemoryStores Default = new();

    public readonly ConcurrentDictionary<string, Device> Devices = new();
    public readonly ConcurrentDictionary<string, TelemetryPoint> Telemetry = new();
    public readonly ConcurrentDictionary<string, CurrentMetricAggregate> Current = new();
    public readonly ConcurrentDictionary<string, TelemetryRollupBucket> Rollups = new();
    public readonly ConcurrentDictionary<Guid, Alert> Alerts = new();

    public void Clear()
    {
        Devices.Clear();
        Telemetry.Clear();
        Current.Clear();
        Rollups.Clear();
        Alerts.Clear();
    }
}


