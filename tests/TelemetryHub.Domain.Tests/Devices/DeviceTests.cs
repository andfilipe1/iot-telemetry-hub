using FluentAssertions;
using TelemetryHub.Domain.Devices;

namespace TelemetryHub.Domain.Tests.Devices;

public sealed class DeviceTests
{
    [Fact]
    public void Create_WithValidData_ShouldCreateSuccessfully()
    {
        // Arrange
        var id = "device-001";
        var name = "Sensor de Temperatura";
        var status = DeviceStatus.Active;

        // Act
        var device = Device.Create(id, name, status);

        // Assert
        device.Should().NotBeNull();
        device.Id.Should().Be(id);
        device.Name.Should().Be(name);
        device.Status.Should().Be(status);
    }

    [Fact]
    public void Create_WithOptionalFields_ShouldIncludeAllFields()
    {
        // Arrange
        var metadata = new Dictionary<string, string?>
        {
            { "type", "sensor" },
            { "location", "sala-1" }
        };

        // Act
        var device = Device.Create(
            "device-001",
            "Sensor",
            DeviceStatus.Active,
            "Descrição",
            "Localização",
            metadata);

        // Assert
        device.Description.Should().Be("Descrição");
        device.Location.Should().Be("Localização");
        device.Metadata.Should().HaveCount(2);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithInvalidId_ShouldThrowArgumentException(string? id)
    {
        // Act & Assert
        var act = () => Device.Create(id!, "Sensor", DeviceStatus.Active);
        act.Should().Throw<ArgumentException>()
            .WithMessage("Device Id não pode ser vazio.*")
            .And.ParamName.Should().Be("id");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithInvalidName_ShouldThrowArgumentException(string? name)
    {
        // Act & Assert
        var act = () => Device.Create("device-001", name!, DeviceStatus.Active);
        act.Should().Throw<ArgumentException>()
            .WithMessage("Nome do dispositivo não pode ser vazio.*")
            .And.ParamName.Should().Be("name");
    }

    [Fact]
    public void Rename_WithValidName_ShouldUpdateName()
    {
        // Arrange
        var device = Device.Create("device-001", "Nome Antigo", DeviceStatus.Active);

        // Act
        device.Rename("Nome Novo");

        // Assert
        device.Name.Should().Be("Nome Novo");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rename_WithInvalidName_ShouldThrowArgumentException(string? newName)
    {
        // Arrange
        var device = Device.Create("device-001", "Nome", DeviceStatus.Active);

        // Act & Assert
        var act = () => device.Rename(newName!);
        act.Should().Throw<ArgumentException>()
            .WithMessage("Nome do dispositivo não pode ser vazio.*")
            .And.ParamName.Should().Be("newName");
    }

    [Fact]
    public void UpdateStatus_ShouldUpdateStatus()
    {
        // Arrange
        var device = Device.Create("device-001", "Sensor", DeviceStatus.Active);

        // Act
        device.UpdateStatus(DeviceStatus.InMaintenance);

        // Assert
        device.Status.Should().Be(DeviceStatus.InMaintenance);
    }

    [Fact]
    public void SetDescription_WithNull_ShouldSetToNull()
    {
        // Arrange
        var device = Device.Create("device-001", "Sensor", DeviceStatus.Active, "Descrição");

        // Act
        device.SetDescription(null);

        // Assert
        device.Description.Should().BeNull();
    }

    [Fact]
    public void ReplaceMetadata_ShouldReplaceMetadata()
    {
        // Arrange
        var device = Device.Create("device-001", "Sensor", DeviceStatus.Active);
        var newMetadata = new Dictionary<string, string?>
        {
            { "key1", "value1" }
        };

        // Act
        device.ReplaceMetadata(newMetadata);

        // Assert
        device.Metadata.Should().HaveCount(1);
        device.Metadata["key1"].Should().Be("value1");
    }

    [Fact]
    public void ToString_ShouldReturnFormattedString()
    {
        // Arrange
        var device = Device.Create("device-001", "Sensor", DeviceStatus.Active);

        // Act
        var result = device.ToString();

        // Assert
        result.Should().Contain("device-001");
        result.Should().Contain("Sensor");
        result.Should().Contain("Active");
    }
}

