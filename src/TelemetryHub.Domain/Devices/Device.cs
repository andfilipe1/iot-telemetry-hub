using System.Collections.ObjectModel;
using System.Linq;

namespace TelemetryHub.Domain.Devices;

public sealed class Device
{
    private static readonly IReadOnlyDictionary<string, string?> EmptyMetadata =
        new ReadOnlyDictionary<string, string?>(new Dictionary<string, string?>());

    private Device(
        string id,
        string name,
        string? description,
        string? location,
        DeviceStatus status,
        IReadOnlyDictionary<string, string?> metadata)
    {
        Id = id;
        Name = name;
        Description = description;
        Location = location;
        Status = status;
        Metadata = metadata;
    }

    public string Id { get; }

    public string Name { get; private set; }

    public string? Description { get; private set; }

    public string? Location { get; private set; }

    public DeviceStatus Status { get; private set; }

    public IReadOnlyDictionary<string, string?> Metadata { get; private set; }

    public static Device Create(
        string id,
        string name,
        DeviceStatus status = DeviceStatus.Active,
        string? description = null,
        string? location = null,
        IReadOnlyDictionary<string, string?>? metadata = null)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("Device Id não pode ser vazio.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Nome do dispositivo não pode ser vazio.", nameof(name));
        }

        var normalizedMetadata = NormalizeMetadata(metadata);

        return new Device(
            id.Trim(),
            name.Trim(),
            description?.Trim(),
            location?.Trim(),
            status,
            normalizedMetadata);
    }

    public void Rename(string newName)
    {
        if (string.IsNullOrWhiteSpace(newName))
        {
            throw new ArgumentException("Nome do dispositivo não pode ser vazio.", nameof(newName));
        }

        Name = newName.Trim();
    }

    public void SetDescription(string? description) => Description = description?.Trim();

    public void SetLocation(string? location) => Location = location?.Trim();

    public void UpdateStatus(DeviceStatus status) => Status = status;

    public void ReplaceMetadata(IReadOnlyDictionary<string, string?>? metadata)
    {
        Metadata = NormalizeMetadata(metadata);
    }

    public override string ToString() => $"{Id} ({Name}) - {Status}";

    private static IReadOnlyDictionary<string, string?> NormalizeMetadata(IReadOnlyDictionary<string, string?>? metadata)
    {
        if (metadata is null)
        {
            return EmptyMetadata;
        }

        if (metadata is ReadOnlyDictionary<string, string?> readOnly)
        {
            return readOnly;
        }

        return new ReadOnlyDictionary<string, string?>(metadata.ToDictionary(static pair => pair.Key, static pair => pair.Value));
    }
}

