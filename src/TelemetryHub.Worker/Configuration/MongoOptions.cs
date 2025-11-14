namespace TelemetryHub.Worker.Configuration;

public sealed class MongoOptions
{
    public const string SectionName = "Mongo";

    public string ConnectionString { get; set; } = string.Empty;
    public string Database { get; set; } = "telemetryhub";
    public string Collection { get; set; } = "raw";
}

