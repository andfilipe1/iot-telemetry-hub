var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var mongoConn = builder.Configuration["Mongo:ConnectionString"];
var mongoDb = builder.Configuration["Mongo:Database"] ?? "telemetryhub";
var mongoCol = builder.Configuration["Mongo:Collection"] ?? "raw";
var pgConn = builder.Configuration["Postgres:ConnectionString"];

var healthChecksBuilder = builder.Services.AddHealthChecks();

if (!string.IsNullOrEmpty(mongoConn))
{
    healthChecksBuilder.AddMongoDb(mongoConn, name: "mongodb", tags: new[] { "db", "mongodb" });
}

if (!string.IsNullOrEmpty(pgConn))
{
    healthChecksBuilder.AddNpgSql(pgConn, name: "postgresql", tags: new[] { "db", "postgresql" });
}

if (!string.IsNullOrEmpty(mongoConn) && !string.IsNullOrEmpty(pgConn))
{
    builder.Services.AddSingleton<TelemetryHub.Domain.Abstractions.ITelemetryRawRepository>(sp =>
        new TelemetryHub.Infrastructure.Mongo.MongoTelemetryRawRepository(mongoConn, mongoDb, mongoCol));
    builder.Services.AddSingleton<TelemetryHub.Domain.Abstractions.ITelemetryAggregateRepository>(sp =>
        new TelemetryHub.Infrastructure.Postgres.PostgresTelemetryAggregateRepository(pgConn));
    builder.Services.AddSingleton<TelemetryHub.Domain.Abstractions.IDeviceReadRepository>(sp =>
        new TelemetryHub.Infrastructure.Postgres.PostgresDeviceReadRepository(pgConn));
    builder.Services.AddSingleton<TelemetryHub.Domain.Abstractions.IAlertReadRepository>(sp =>
        new TelemetryHub.Infrastructure.Postgres.PostgresAlertReadRepository(pgConn));
}
else
{
    builder.Services.AddSingleton<TelemetryHub.Domain.Abstractions.IDeviceReadRepository, TelemetryHub.Infrastructure.InMemory.DeviceReadRepository>();
    builder.Services.AddSingleton<TelemetryHub.Domain.Abstractions.ITelemetryRawRepository, TelemetryHub.Infrastructure.InMemory.TelemetryRawRepository>();
    builder.Services.AddSingleton<TelemetryHub.Domain.Abstractions.ITelemetryAggregateRepository, TelemetryHub.Infrastructure.InMemory.TelemetryAggregateRepository>();
    builder.Services.AddSingleton<TelemetryHub.Domain.Abstractions.IAlertReadRepository, TelemetryHub.Infrastructure.InMemory.AlertReadRepository>();
}

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var result = System.Text.Json.JsonSerializer.Serialize(new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description,
                exception = e.Value.Exception?.Message,
                duration = e.Value.Duration.TotalMilliseconds
            })
        });
        await context.Response.WriteAsync(result);
    }
});

var v1 = app.MapGroup("/v1");

v1.MapGet("/devices", async (
    [AsParameters] QueryDeviceParams p,
    TelemetryHub.Domain.Abstractions.IDeviceReadRepository repo,
    CancellationToken ct) =>
{
    var filter = new TelemetryHub.Domain.Devices.DeviceFilter
    {
        Query = p.q,
        Status = p.status
    };
    var pagination = TelemetryHub.Domain.Common.Pagination.Create(p.page <= 0 ? 1 : p.page, p.pageSize <= 0 ? 50 : p.pageSize);
    var result = await repo.BrowseAsync(filter, pagination, ct);
    return Results.Ok(result);
});

v1.MapGet("/devices/{id}", async (
    string id,
    TelemetryHub.Domain.Abstractions.IDeviceReadRepository repo,
    CancellationToken ct) =>
{
    var d = await repo.GetByIdAsync(id, ct);
    return d is null ? Results.NotFound() : Results.Ok(d);
});

v1.MapGet("/devices/{id}/telemetry/{metric}", async (
    string id,
    string metric,
    DateTimeOffset? start,
    DateTimeOffset? end,
    int page,
    int pageSize,
    TelemetryHub.Domain.Abstractions.ITelemetryRawRepository repo,
    CancellationToken ct) =>
{
    var range = TelemetryHub.Domain.Common.TimeRange.Create(
        start ?? DateTimeOffset.UtcNow.AddHours(-1),
        end ?? DateTimeOffset.UtcNow);
    var criteria = new TelemetryHub.Domain.Telemetry.TelemetryQueryCriteria
    {
        DeviceId = id,
        Metric = metric,
        Range = range,
        Pagination = TelemetryHub.Domain.Common.Pagination.Create(page <= 0 ? 1 : page, pageSize <= 0 ? 50 : pageSize)
    };
    var res = await repo.QueryAsync(criteria, ct);
    return Results.Ok(res);
});

v1.MapGet("/devices/{id}/aggregates/current", async (
    string id,
    TelemetryHub.Domain.Abstractions.ITelemetryAggregateRepository repo,
    CancellationToken ct) =>
{
    var items = await repo.GetCurrentForDeviceAsync(id, ct);
    return Results.Ok(items);
});

v1.MapGet("/devices/{id}/aggregates/{metric}/history", async (
    string id,
    string metric,
    DateTimeOffset? start,
    DateTimeOffset? end,
    string? bucket,
    TelemetryHub.Domain.Abstractions.ITelemetryAggregateRepository repo,
    CancellationToken ct) =>
{
    var gran = bucket?.ToLowerInvariant() == "day"
        ? TelemetryHub.Domain.Aggregates.RollupGranularity.Day
        : TelemetryHub.Domain.Aggregates.RollupGranularity.Hour;
    var s = start ?? DateTimeOffset.UtcNow.AddDays(-1);
    var e = end ?? DateTimeOffset.UtcNow;
    var items = await repo.GetRollupAsync(id, metric, s, e, gran, ct);
    return Results.Ok(items);
});

v1.MapGet("/devices/{id}/alerts", async (
    string id,
    DateTimeOffset? start,
    DateTimeOffset? end,
    TelemetryHub.Domain.Rules.AlertSeverity? severity,
    int page,
    int pageSize,
    TelemetryHub.Domain.Abstractions.IAlertReadRepository repo,
    CancellationToken ct) =>
{
    var range = TelemetryHub.Domain.Common.TimeRange.Create(
        start ?? DateTimeOffset.UtcNow.AddDays(-1),
        end ?? DateTimeOffset.UtcNow);
    var pagination = TelemetryHub.Domain.Common.Pagination.Create(page <= 0 ? 1 : page, pageSize <= 0 ? 50 : pageSize);
    var res = await repo.QueryAsync(id, range, pagination, severity, ct);
    return Results.Ok(res);
});

app.Run();

internal sealed record QueryDeviceParams(string? q, TelemetryHub.Domain.Devices.DeviceStatus? status, int page = 1, int pageSize = 50);

public partial class Program { }
