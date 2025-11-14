using Dapper;
using Npgsql;
using TelemetryHub.Domain.Abstractions;
using TelemetryHub.Domain.Aggregates;

namespace TelemetryHub.Infrastructure.Postgres;

public sealed class PostgresTelemetryAggregateRepository : ITelemetryAggregateRepository
{
    private readonly string _connectionString;

    public PostgresTelemetryAggregateRepository(string connectionString)
    {
        _connectionString = connectionString;
        EnsureSchemaAsync().GetAwaiter().GetResult();
    }

    private async Task EnsureSchemaAsync()
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        const string sql = @"
create table if not exists current_metrics (
  device_id text not null,
  metric text not null,
  last_updated_at timestamptz not null,
  value double precision not null,
  sample_count bigint not null,
  primary key (device_id, metric)
);

create table if not exists rollup_buckets (
  device_id text not null,
  metric text not null,
  bucket_start timestamptz not null,
  bucket_end timestamptz not null,
  granularity smallint not null, -- 1=Hour, 2=Day
  count bigint not null,
  min double precision not null,
  max double precision not null,
  sum double precision not null,
  primary key (device_id, metric, bucket_start, granularity)
);
";
        await conn.ExecuteAsync(sql);
    }

    public async Task<CurrentMetricAggregate?> GetCurrentAsync(string deviceId, string metric, CancellationToken cancellationToken = default)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        const string sql = @"select device_id as DeviceId, metric as Metric, last_updated_at as LastUpdatedAt, value as Value, sample_count as SampleCount
                             from current_metrics where device_id=@deviceId and metric=@metric";
        return await conn.QueryFirstOrDefaultAsync<CurrentMetricAggregate>(sql, new { deviceId, metric });
    }

    public async Task<IReadOnlyCollection<CurrentMetricAggregate>> GetCurrentForDeviceAsync(string deviceId, CancellationToken cancellationToken = default)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        const string sql = @"select device_id as DeviceId, metric as Metric, last_updated_at as LastUpdatedAt, value as Value, sample_count as SampleCount
                             from current_metrics where device_id=@deviceId order by metric";
        var res = await conn.QueryAsync<CurrentMetricAggregate>(sql, new { deviceId });
        return res.ToArray();
    }

    public async Task<IReadOnlyCollection<TelemetryRollupBucket>> GetRollupAsync(string deviceId, string metric, DateTimeOffset start, DateTimeOffset end, RollupGranularity granularity, CancellationToken cancellationToken = default)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        const string sql = @"select device_id as DeviceId, metric as Metric, bucket_start as BucketStart, bucket_end as BucketEnd,
                                    granularity as Granularity, count as Count, min as Min, max as Max, sum as Sum
                             from rollup_buckets
                             where device_id=@deviceId and metric=@metric and granularity=@granularity
                               and bucket_start>=@start and bucket_start<@end
                             order by bucket_start";
        var res = await conn.QueryAsync<TelemetryRollupBucket>(sql, new
        {
            deviceId,
            metric,
            granularity = (short)granularity,
            start = start.UtcDateTime,
            end = end.UtcDateTime
        });
        return res.ToArray();
    }

    public async Task UpsertCurrentAsync(CurrentMetricAggregate aggregate, CancellationToken cancellationToken = default)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        const string sql = @"insert into current_metrics(device_id, metric, last_updated_at, value, sample_count)
                             values (@DeviceId, @Metric, @LastUpdatedAt, @Value, @SampleCount)
                             on conflict (device_id, metric) do update set
                               last_updated_at = excluded.last_updated_at,
                               value = excluded.value,
                               sample_count = excluded.sample_count";
        await conn.ExecuteAsync(sql, aggregate);
    }

    public async Task UpsertRollupAsync(TelemetryRollupBucket bucket, CancellationToken cancellationToken = default)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        const string sql = @"insert into rollup_buckets(device_id, metric, bucket_start, bucket_end, granularity, count, min, max, sum)
                             values (@DeviceId, @Metric, @BucketStart, @BucketEnd, @Granularity, @Count, @Min, @Max, @Sum)
                             on conflict (device_id, metric, bucket_start, granularity) do update set
                               count = excluded.count,
                               min = excluded.min,
                               max = excluded.max,
                               sum = excluded.sum,
                               bucket_end = excluded.bucket_end";
        await conn.ExecuteAsync(sql, new
        {
            bucket.DeviceId,
            bucket.Metric,
            BucketStart = bucket.BucketStart.UtcDateTime,
            BucketEnd = bucket.BucketEnd.UtcDateTime,
            Granularity = (short)bucket.Granularity,
            bucket.Count,
            bucket.Min,
            bucket.Max,
            bucket.Sum
        });
    }
}


