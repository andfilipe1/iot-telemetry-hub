using Dapper;
using Npgsql;
using TelemetryHub.Domain.Abstractions;
using TelemetryHub.Domain.Common;
using TelemetryHub.Domain.Rules;

namespace TelemetryHub.Infrastructure.Postgres;

public sealed class PostgresAlertReadRepository : IAlertReadRepository
{
    private readonly string _connectionString;

    public PostgresAlertReadRepository(string connectionString)
    {
        _connectionString = connectionString;
        EnsureSchemaAsync().GetAwaiter().GetResult();
    }

    private async Task EnsureSchemaAsync()
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        const string sql = @"
create table if not exists alerts (
  id uuid primary key,
  device_id text not null,
  metric text not null,
  rule_id text not null,
  severity smallint not null, -- 0=Info, 1=Warning, 2=Error, 3=Critical
  message text not null,
  triggered_at timestamptz not null
);

create index if not exists idx_alerts_device on alerts(device_id);
create index if not exists idx_alerts_triggered on alerts(triggered_at);
create index if not exists idx_alerts_severity on alerts(severity);
";
        await conn.ExecuteAsync(sql);
    }

    public async Task<PagedResult<Alert>> QueryAsync(string deviceId, TimeRange range, Pagination pagination, AlertSeverity? severity, CancellationToken cancellationToken = default)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        var whereClauses = new List<string> 
        { 
            "device_id = @deviceId",
            "triggered_at >= @start",
            "triggered_at < @end"
        };
        var parameters = new DynamicParameters();
        parameters.Add("deviceId", deviceId);
        parameters.Add("start", range.Start.UtcDateTime);
        parameters.Add("end", range.End.UtcDateTime);
        parameters.Add("offset", pagination.Offset);
        parameters.Add("limit", pagination.PageSize);

        if (severity.HasValue)
        {
            whereClauses.Add("severity = @severity");
            parameters.Add("severity", (short)severity.Value);
        }

        var where = string.Join(" and ", whereClauses);
        var sql = $@"
select id, device_id as DeviceId, metric as Metric, rule_id as RuleId, severity as Severity, message as Message, triggered_at as TriggeredAt
from alerts
where {where}
order by triggered_at desc
offset @offset limit @limit";

        var items = (await conn.QueryAsync<Alert>(sql, parameters)).ToArray();

        var countSql = $"select count(*) from alerts where {where}";
        var total = await conn.QuerySingleAsync<long>(countSql, parameters);

        return new PagedResult<Alert>(items, total, pagination);
    }
}

