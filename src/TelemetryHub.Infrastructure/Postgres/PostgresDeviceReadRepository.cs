using Dapper;
using Npgsql;
using TelemetryHub.Domain.Abstractions;
using TelemetryHub.Domain.Common;
using TelemetryHub.Domain.Devices;

namespace TelemetryHub.Infrastructure.Postgres;

public sealed class PostgresDeviceReadRepository : IDeviceReadRepository
{
    private readonly string _connectionString;

    public PostgresDeviceReadRepository(string connectionString)
    {
        _connectionString = connectionString;
        EnsureSchemaAsync().GetAwaiter().GetResult();
    }

    private async Task EnsureSchemaAsync()
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        const string sql = @"
create table if not exists devices (
  id text primary key,
  name text not null,
  description text,
  location text,
  status smallint not null, -- 0=Unknown, 1=Active, 2=InMaintenance, 3=Inactive, 4=Decommissioned
  metadata jsonb
);

create index if not exists idx_devices_status on devices(status);
create index if not exists idx_devices_name on devices(name);
";
        await conn.ExecuteAsync(sql);
    }

    public async Task<PagedResult<Device>> BrowseAsync(DeviceFilter filter, Pagination pagination, CancellationToken cancellationToken = default)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        var whereClauses = new List<string> { "1=1" };
        var parameters = new DynamicParameters();
        parameters.Add("offset", pagination.Offset);
        parameters.Add("limit", pagination.PageSize);

        if (!string.IsNullOrWhiteSpace(filter.Query))
        {
            whereClauses.Add("(name ilike @query or id ilike @query or description ilike @query)");
            parameters.Add("query", $"%{filter.Query}%");
        }

        if (filter.Status.HasValue)
        {
            whereClauses.Add("status = @status");
            parameters.Add("status", (short)filter.Status.Value);
        }

        var where = string.Join(" and ", whereClauses);
        var sql = $@"
select id, name, description, location, status, metadata
from devices
where {where}
order by name
offset @offset limit @limit";

        var dtos = await conn.QueryAsync<DeviceDto>(sql, parameters);
        var items = dtos.Select(Map).ToArray();

        var countSql = $"select count(*) from devices where {where}";
        var total = await conn.QuerySingleAsync<long>(countSql, parameters);

        return new PagedResult<Device>(items, total, pagination);
    }

    public async Task<Device?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        const string sql = @"
select id, name, description, location, status, metadata
from devices
where id = @id";

        var dto = await conn.QueryFirstOrDefaultAsync<DeviceDto>(sql, new { id });
        return dto is null ? null : Map(dto);
    }

    private static Device Map(DeviceDto dto)
    {
        IReadOnlyDictionary<string, string?>? metadata = null;
        if (dto.Metadata is not null && dto.Metadata.Count > 0)
        {
            metadata = new System.Collections.ObjectModel.ReadOnlyDictionary<string, string?>(
                dto.Metadata.ToDictionary(
                    kv => kv.Key,
                    kv => kv.Value?.ToString()));
        }

        return Device.Create(
            dto.Id,
            dto.Name,
            (DeviceStatus)dto.Status,
            dto.Description,
            dto.Location,
            metadata);
    }

    private sealed class DeviceDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Location { get; set; }
        public short Status { get; set; }
        public Dictionary<string, object>? Metadata { get; set; }
    }
}

