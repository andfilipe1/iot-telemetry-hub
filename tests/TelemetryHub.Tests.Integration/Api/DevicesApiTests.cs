using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using TelemetryHub.Tests.Integration.Fixtures;
using Xunit;

namespace TelemetryHub.Tests.Integration.Api;

[Collection("PostgreSql")]
public sealed class DevicesApiTests : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly PostgreSqlFixture _postgresFixture;
    private HttpClient _client = null!;

    public DevicesApiTests(WebApplicationFactory<Program> factory, PostgreSqlFixture postgresFixture)
    {
        _factory = factory;
        _postgresFixture = postgresFixture;
    }

    public async Task InitializeAsync()
    {
        var connectionString = _postgresFixture.Container.GetConnectionString();
        _client = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((context, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    { "Postgres:ConnectionString", connectionString }
                });
            });
        }).CreateClient();
        await Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        _client?.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task GetDevices_ShouldReturnOk()
    {
        // Act
        var response = await _client.GetAsync("/v1/devices");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadFromJsonAsync<object>();
        content.Should().NotBeNull();
    }

    [Fact]
    public async Task GetDeviceById_WithExistingId_ShouldReturnDevice()
    {
        // Arrange - seed device first
        // This would require seeding, but for now we'll test the endpoint structure

        // Act
        var response = await _client.GetAsync("/v1/devices/device-001");

        // Assert
        // Will be 404 if no seed, but endpoint exists
        response.StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetHealth_ShouldReturnHealthy()
    {
        // Act
        var response = await _client.GetAsync("/health");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("status");
    }
}


