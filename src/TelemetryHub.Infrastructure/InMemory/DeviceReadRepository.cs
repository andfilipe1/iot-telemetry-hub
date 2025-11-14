using System.Linq;
using TelemetryHub.Domain.Abstractions;
using TelemetryHub.Domain.Common;
using TelemetryHub.Domain.Devices;

namespace TelemetryHub.Infrastructure.InMemory;

public sealed class DeviceReadRepository : IDeviceReadRepository
{
    public Task<PagedResult<Device>> BrowseAsync(DeviceFilter filter, Pagination pagination, CancellationToken cancellationToken = default)
    {
        var query = InMemoryStores.Default.Devices.Values.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(filter.Query))
        {
            var q = filter.Query!.Trim().ToLowerInvariant();
            query = query.Where(d =>
                d.Id.ToLowerInvariant().Contains(q) ||
                d.Name.ToLowerInvariant().Contains(q) ||
                (d.Description ?? string.Empty).ToLowerInvariant().Contains(q) ||
                (d.Location ?? string.Empty).ToLowerInvariant().Contains(q));
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(d => d.Status == filter.Status.Value);
        }

        var total = query.LongCount();
        var items = query
            .OrderBy(d => d.Id)
            .Skip(pagination.Offset)
            .Take(pagination.PageSize)
            .ToArray();

        return Task.FromResult(new PagedResult<Device>(items, total, pagination));
    }

    public Task<Device?> GetByIdAsync(string deviceId, CancellationToken cancellationToken = default)
    {
        InMemoryStores.Default.Devices.TryGetValue(deviceId, out var device);
        return Task.FromResult(device);
    }
}


