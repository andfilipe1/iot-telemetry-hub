using FluentAssertions;
using MongoDB.Driver;
using TelemetryHub.Domain.Abstractions;
using TelemetryHub.Domain.Common;
using TelemetryHub.Domain.Telemetry;
using TelemetryHub.Infrastructure.Mongo;
using TelemetryHub.Tests.Integration.Fixtures;

namespace TelemetryHub.Tests.Integration.Infrastructure;

[Collection("MongoDb")]
public sealed class MongoTelemetryRawRepositoryIntegrationTests : IAsyncLifetime
{
    private readonly MongoDbFixture _fixture;
    private ITelemetryRawRepository _repository = null!;
    private string _connectionString = null!;

    public MongoTelemetryRawRepositoryIntegrationTests(MongoDbFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        _connectionString = _fixture.Container.GetConnectionString();
        _repository = new MongoTelemetryRawRepository(_connectionString, "testdb", "raw");
        await Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        // Cleanup
        var client = new MongoClient(_connectionString);
        await client.DropDatabaseAsync("testdb");
    }

    [Fact]
    public async Task AppendAsync_ShouldStoreTelemetryPoint()
    {
        // Arrange
        var point = TelemetryPoint.Create(
            "evt-001",
            "device-001",
            "temperature",
            DateTimeOffset.UtcNow,
            23.5);

        // Act
        await _repository.AppendAsync(point);

        // Assert
        var criteria = new TelemetryQueryCriteria
        {
            DeviceId = "device-001",
            Metric = "temperature",
            Range = TimeRange.Create(
                DateTimeOffset.UtcNow.AddHours(-1),
                DateTimeOffset.UtcNow.AddHours(1)),
            Pagination = Pagination.Create(1, 50)
        };

        var result = await _repository.QueryAsync(criteria);
        result.Items.Should().ContainSingle();
        result.Items.First().EventId.Should().Be("evt-001");
        result.Items.First().Value.Should().Be(23.5);
    }

    [Fact]
    public async Task AppendAsync_WithDuplicateEventId_ShouldBeIdempotent()
    {
        // Arrange
        var point = TelemetryPoint.Create(
            "evt-001",
            "device-001",
            "temperature",
            DateTimeOffset.UtcNow,
            23.5);

        // Act
        await _repository.AppendAsync(point);
        await _repository.AppendAsync(point); // Duplicate

        // Assert
        var criteria = new TelemetryQueryCriteria
        {
            DeviceId = "device-001",
            Metric = "temperature",
            Range = TimeRange.Create(
                DateTimeOffset.UtcNow.AddHours(-1),
                DateTimeOffset.UtcNow.AddHours(1)),
            Pagination = Pagination.Create(1, 50)
        };

        var result = await _repository.QueryAsync(criteria);
        result.Items.Should().ContainSingle(); // Should only have one
    }

    [Fact]
    public async Task QueryAsync_WithTimeRange_ShouldReturnOnlyPointsInRange()
    {
        // Arrange
        var now = DateTimeOffset.UtcNow;
        var point1 = TelemetryPoint.Create("evt-001", "device-001", "temperature", now.AddHours(-2), 20.0);
        var point2 = TelemetryPoint.Create("evt-002", "device-001", "temperature", now, 23.0);
        var point3 = TelemetryPoint.Create("evt-003", "device-001", "temperature", now.AddHours(2), 25.0);

        await _repository.AppendAsync(point1);
        await _repository.AppendAsync(point2);
        await _repository.AppendAsync(point3);

        // Act
        var criteria = new TelemetryQueryCriteria
        {
            DeviceId = "device-001",
            Metric = "temperature",
            Range = TimeRange.Create(now.AddHours(-1), now.AddHours(1)),
            Pagination = Pagination.Create(1, 50)
        };

        var result = await _repository.QueryAsync(criteria);

        // Assert
        result.Items.Should().ContainSingle();
        result.Items.First().EventId.Should().Be("evt-002");
    }

    [Fact]
    public async Task QueryAsync_WithPagination_ShouldRespectPagination()
    {
        // Arrange
        var now = DateTimeOffset.UtcNow;
        for (int i = 0; i < 10; i++)
        {
            var point = TelemetryPoint.Create(
                $"evt-{i:D3}",
                "device-001",
                "temperature",
                now.AddMinutes(i),
                20.0 + i);
            await _repository.AppendAsync(point);
        }

        // Act
        var criteria = new TelemetryQueryCriteria
        {
            DeviceId = "device-001",
            Metric = "temperature",
            Range = TimeRange.Create(now.AddHours(-1), now.AddHours(1)),
            Pagination = Pagination.Create(1, 5)
        };

        var result = await _repository.QueryAsync(criteria);

        // Assert
        result.Items.Should().HaveCount(5);
        result.TotalItems.Should().Be(10);
    }
}

