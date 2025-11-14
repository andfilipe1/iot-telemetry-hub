using Testcontainers.MongoDb;

namespace TelemetryHub.Tests.Integration.Fixtures;

public sealed class MongoDbFixture : IAsyncLifetime
{
    public MongoDbContainer Container { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        Container = new MongoDbBuilder()
            .WithImage("mongo:7")
            .Build();

        await Container.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await Container.DisposeAsync();
    }
}

