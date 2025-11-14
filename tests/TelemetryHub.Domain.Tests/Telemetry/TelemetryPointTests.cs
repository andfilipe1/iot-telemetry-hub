using FluentAssertions;
using TelemetryHub.Domain.Telemetry;

namespace TelemetryHub.Domain.Tests.Telemetry;

public sealed class TelemetryPointTests
{
    [Fact]
    public void Create_WithValidData_ShouldCreateSuccessfully()
    {
        // Arrange
        var eventId = "evt-001";
        var deviceId = "device-001";
        var metric = "temperature";
        var timestamp = DateTimeOffset.UtcNow;
        var value = 23.5;

        // Act
        var point = TelemetryPoint.Create(eventId, deviceId, metric, timestamp, value);

        // Assert
        point.Should().NotBeNull();
        point.EventId.Should().Be(eventId);
        point.DeviceId.Should().Be(deviceId);
        point.Metric.Should().Be(metric.ToLowerInvariant());
        point.Timestamp.Should().Be(timestamp);
        point.Value.Should().Be(value);
    }

    [Fact]
    public void Create_WithWhitespace_ShouldTrimValues()
    {
        // Arrange
        var eventId = "  evt-001  ";
        var deviceId = "  device-001  ";
        var metric = "  TEMPERATURE  ";

        // Act
        var point = TelemetryPoint.Create(eventId, deviceId, metric, DateTimeOffset.UtcNow, 23.5);

        // Assert
        point.EventId.Should().Be("evt-001");
        point.DeviceId.Should().Be("device-001");
        point.Metric.Should().Be("temperature");
    }

    [Fact]
    public void Create_WithMetadata_ShouldIncludeMetadata()
    {
        // Arrange
        var metadata = new Dictionary<string, string>
        {
            { "unit", "celsius" },
            { "sensor", "dht22" }
        };

        // Act
        var point = TelemetryPoint.Create("evt-001", "device-001", "temperature", DateTimeOffset.UtcNow, 23.5, metadata);

        // Assert
        point.Metadata.Should().NotBeNull();
        point.Metadata!.Should().HaveCount(2);
        point.Metadata!["unit"].Should().Be("celsius");
        point.Metadata!["sensor"].Should().Be("dht22");
    }

    [Fact]
    public void Create_WithNullMetadata_ShouldReturnNull()
    {
        // Act
        var point = TelemetryPoint.Create("evt-001", "device-001", "temperature", DateTimeOffset.UtcNow, 23.5, null);

        // Assert
        point.Metadata.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithInvalidEventId_ShouldThrowArgumentException(string? eventId)
    {
        // Act & Assert
        var act = () => TelemetryPoint.Create(eventId!, "device-001", "temperature", DateTimeOffset.UtcNow, 23.5);
        act.Should().Throw<ArgumentException>()
            .WithMessage("EventId não pode ser vazio.*")
            .And.ParamName.Should().Be("eventId");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithInvalidDeviceId_ShouldThrowArgumentException(string? deviceId)
    {
        // Act & Assert
        var act = () => TelemetryPoint.Create("evt-001", deviceId ?? string.Empty, "temperature", DateTimeOffset.UtcNow, 23.5);
        act.Should().Throw<ArgumentException>()
            .WithMessage("DeviceId não pode ser vazio.*")
            .And.ParamName.Should().Be("deviceId");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithInvalidMetric_ShouldThrowArgumentException(string? metric)
    {
        // Act & Assert
        var act = () => TelemetryPoint.Create("evt-001", "device-001", metric ?? string.Empty, DateTimeOffset.UtcNow, 23.5);
        act.Should().Throw<ArgumentException>()
            .WithMessage("Metric não pode ser vazio.*")
            .And.ParamName.Should().Be("metric");
    }

    [Fact]
    public void ToString_ShouldReturnFormattedString()
    {
        // Arrange
        var timestamp = new DateTimeOffset(2025, 1, 11, 10, 0, 0, TimeSpan.Zero);
        var point = TelemetryPoint.Create("evt-001", "device-001", "temperature", timestamp, 23.5);

        // Act
        var result = point.ToString();

        // Assert
        result.Should().Contain("device-001");
        result.Should().Contain("temperature");
        // Value can be formatted with comma or dot depending on culture
        result.Should().Match("*23*5*");
    }
}

