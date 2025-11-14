using FluentAssertions;
using TelemetryHub.Domain.Common;

namespace TelemetryHub.Domain.Tests.Common;

public sealed class TimeRangeTests
{
    [Fact]
    public void Create_WithValidRange_ShouldCreateSuccessfully()
    {
        // Arrange
        var start = DateTimeOffset.UtcNow;
        var end = start.AddHours(1);

        // Act
        var range = TimeRange.Create(start, end);

        // Assert
        range.Start.Should().Be(start);
        range.End.Should().Be(end);
        range.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Create_WithStartGreaterThanEnd_ShouldThrowArgumentException()
    {
        // Arrange
        var start = DateTimeOffset.UtcNow;
        var end = start.AddHours(-1);

        // Act & Assert
        var act = () => TimeRange.Create(start, end);
        act.Should().Throw<ArgumentException>()
            .WithMessage("Start não pode ser maior que End.*")
            .And.ParamName.Should().Be("start");
    }

    [Fact]
    public void Contains_WithValueInRange_ShouldReturnTrue()
    {
        // Arrange
        var start = DateTimeOffset.UtcNow;
        var end = start.AddHours(1);
        var range = TimeRange.Create(start, end);
        var value = start.AddMinutes(30);

        // Act
        var result = range.Contains(value);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void Contains_WithValueAtStart_ShouldReturnTrue()
    {
        // Arrange
        var start = DateTimeOffset.UtcNow;
        var end = start.AddHours(1);
        var range = TimeRange.Create(start, end);

        // Act
        var result = range.Contains(start);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void Contains_WithValueAtEnd_ShouldReturnFalse()
    {
        // Arrange
        var start = DateTimeOffset.UtcNow;
        var end = start.AddHours(1);
        var range = TimeRange.Create(start, end);

        // Act
        var result = range.Contains(end);

        // Assert
        result.Should().BeFalse(); // Range is [start, end)
    }

    [Fact]
    public void Contains_WithValueBeforeStart_ShouldReturnFalse()
    {
        // Arrange
        var start = DateTimeOffset.UtcNow;
        var end = start.AddHours(1);
        var range = TimeRange.Create(start, end);
        var value = start.AddHours(-1);

        // Act
        var result = range.Contains(value);

        // Assert
        result.Should().BeFalse();
    }
}

