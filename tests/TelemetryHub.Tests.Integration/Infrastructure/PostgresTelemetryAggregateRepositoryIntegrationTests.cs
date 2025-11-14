using Dapper;
using FluentAssertions;
using Npgsql;
using TelemetryHub.Domain.Aggregates;
using TelemetryHub.Domain.Abstractions;
using TelemetryHub.Infrastructure.Postgres;
using TelemetryHub.Tests.Integration.Fixtures;

namespace TelemetryHub.Tests.Integration.Infrastructure;

[Collection("PostgreSql")]
public sealed class PostgresTelemetryAggregateRepositoryIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlFixture _fixture;
    private ITelemetryAggregateRepository _repository = null!;
    private string _connectionString = null!;

    public PostgresTelemetryAggregateRepositoryIntegrationTests(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync()
    {
        _connectionString = _fixture.Container.GetConnectionString();
        _repository = new PostgresTelemetryAggregateRepository(_connectionString);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        // Cleanup
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await conn.ExecuteAsync("TRUNCATE TABLE current_metrics, rollup_buckets CASCADE");
    }

    [Fact]
    public async Task UpsertCurrentAsync_ShouldCreateNewAggregate()
    {
        // Arrange
        var aggregate = new CurrentMetricAggregate(
            "device-001",
            "temperature",
            DateTimeOffset.UtcNow,
            23.5,
            1);

        // Act
        await _repository.UpsertCurrentAsync(aggregate);

        // Assert
        var result = await _repository.GetCurrentAsync("device-001", "temperature");
        result.Should().NotBeNull();
        result!.Value.Should().Be(23.5);
        result.SampleCount.Should().Be(1);
    }

    [Fact]
    public async Task UpsertCurrentAsync_ShouldUpdateExistingAggregate()
    {
        // Arrange
        var aggregate1 = new CurrentMetricAggregate(
            "device-001",
            "temperature",
            DateTimeOffset.UtcNow,
            23.5,
            1);

        var aggregate2 = new CurrentMetricAggregate(
            "device-001",
            "temperature",
            DateTimeOffset.UtcNow.AddMinutes(1),
            24.0,
            2);

        // Act
        await _repository.UpsertCurrentAsync(aggregate1);
        await _repository.UpsertCurrentAsync(aggregate2);

        // Assert
        var result = await _repository.GetCurrentAsync("device-001", "temperature");
        result.Should().NotBeNull();
        result!.Value.Should().Be(24.0);
        result.SampleCount.Should().Be(2);
    }

    [Fact]
    public async Task GetCurrentForDeviceAsync_ShouldReturnAllMetricsForDevice()
    {
        // Arrange
        var aggregate1 = new CurrentMetricAggregate("device-001", "temperature", DateTimeOffset.UtcNow, 23.5, 1);
        var aggregate2 = new CurrentMetricAggregate("device-001", "humidity", DateTimeOffset.UtcNow, 60.0, 1);

        await _repository.UpsertCurrentAsync(aggregate1);
        await _repository.UpsertCurrentAsync(aggregate2);

        // Act
        var result = await _repository.GetCurrentForDeviceAsync("device-001");

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(a => a.Metric == "temperature");
        result.Should().Contain(a => a.Metric == "humidity");
    }

    [Fact]
    public async Task UpsertRollupAsync_ShouldCreateNewRollup()
    {
        // Arrange
        var bucketStart = new DateTimeOffset(2025, 1, 11, 10, 0, 0, TimeSpan.Zero);
        var bucketEnd = bucketStart.AddHours(1);
        var rollup = new TelemetryRollupBucket(
            "device-001",
            "temperature",
            bucketStart,
            bucketEnd,
            RollupGranularity.Hour,
            1,
            23.0,
            23.0,
            23.0);

        // Act
        await _repository.UpsertRollupAsync(rollup);

        // Assert
        var result = await _repository.GetRollupAsync(
            "device-001",
            "temperature",
            bucketStart,
            bucketEnd,
            RollupGranularity.Hour);

        result.Should().ContainSingle();
        result.First().Count.Should().Be(1);
        result.First().Min.Should().Be(23.0);
    }

    [Fact]
    public async Task UpsertRollupAsync_ShouldUpdateExistingRollup()
    {
        // Arrange
        var bucketStart = new DateTimeOffset(2025, 1, 11, 10, 0, 0, TimeSpan.Zero);
        var bucketEnd = bucketStart.AddHours(1);
        var rollup1 = new TelemetryRollupBucket("device-001", "temperature", bucketStart, bucketEnd, RollupGranularity.Hour, 1, 23.0, 23.0, 23.0);
        var rollup2 = new TelemetryRollupBucket("device-001", "temperature", bucketStart, bucketEnd, RollupGranularity.Hour, 2, 22.0, 24.0, 46.0);

        // Act
        await _repository.UpsertRollupAsync(rollup1);
        await _repository.UpsertRollupAsync(rollup2);

        // Assert
        var result = await _repository.GetRollupAsync(
            "device-001",
            "temperature",
            bucketStart,
            bucketEnd,
            RollupGranularity.Hour);

        result.Should().ContainSingle();
        result.First().Count.Should().Be(2);
        result.First().Min.Should().Be(22.0);
        result.First().Max.Should().Be(24.0);
    }
}

