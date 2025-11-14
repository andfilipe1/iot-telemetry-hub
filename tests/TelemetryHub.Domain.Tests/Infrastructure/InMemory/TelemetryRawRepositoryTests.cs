using FluentAssertions;
using TelemetryHub.Domain.Abstractions;
using TelemetryHub.Domain.Common;
using TelemetryHub.Domain.Telemetry;
using TelemetryHub.Infrastructure.InMemory;

namespace TelemetryHub.Domain.Tests.Infrastructure.InMemory;

public sealed class TelemetryRawRepositoryTests : IDisposable
{
    private readonly ITelemetryRawRepository _repository;
    private readonly InMemoryStores _stores;

    public TelemetryRawRepositoryTests()
    {
        _stores = new InMemoryStores();
        _repository = new TelemetryRawRepository(_stores);
    }

    public void Dispose()
    {
        _stores.Clear();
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

