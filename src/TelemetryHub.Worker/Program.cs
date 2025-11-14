using TelemetryHub.Worker;
using TelemetryHub.Worker.Configuration;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName));
builder.Services.Configure<MongoOptions>(
    builder.Configuration.GetSection(MongoOptions.SectionName));
builder.Services.Configure<PostgresOptions>(
    builder.Configuration.GetSection(PostgresOptions.SectionName));

var rabbitMqOptions = builder.Configuration.GetSection(RabbitMqOptions.SectionName).Get<RabbitMqOptions>();
var mongoOptions = builder.Configuration.GetSection(MongoOptions.SectionName).Get<MongoOptions>();
var postgresOptions = builder.Configuration.GetSection(PostgresOptions.SectionName).Get<PostgresOptions>();

if (rabbitMqOptions is null || string.IsNullOrWhiteSpace(rabbitMqOptions.HostName))
{
    throw new InvalidOperationException("RabbitMq:HostName é obrigatório.");
}

if (mongoOptions is null || string.IsNullOrWhiteSpace(mongoOptions.ConnectionString))
{
    throw new InvalidOperationException("Mongo:ConnectionString é obrigatório.");
}

if (postgresOptions is null || string.IsNullOrWhiteSpace(postgresOptions.ConnectionString))
{
    throw new InvalidOperationException("Postgres:ConnectionString é obrigatório.");
}

builder.Services.AddSingleton<TelemetryConsumerService>();
builder.Services.AddHostedService(static sp => sp.GetRequiredService<TelemetryConsumerService>());

var host = builder.Build();
host.Run();
