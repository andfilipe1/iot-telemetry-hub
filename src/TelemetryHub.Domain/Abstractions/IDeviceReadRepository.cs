using TelemetryHub.Domain.Common;
using TelemetryHub.Domain.Devices;

namespace TelemetryHub.Domain.Abstractions;

public interface IDeviceReadRepository
{
    Task<PagedResult<Device>> BrowseAsync(DeviceFilter filter, Pagination pagination, CancellationToken cancellationToken = default);

    Task<Device?> GetByIdAsync(string deviceId, CancellationToken cancellationToken = default);
}

