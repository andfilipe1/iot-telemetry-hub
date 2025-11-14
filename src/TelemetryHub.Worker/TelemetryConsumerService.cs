using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using TelemetryHub.Domain.Abstractions;
using TelemetryHub.Domain.Aggregates;
using TelemetryHub.Domain.Telemetry;
using TelemetryHub.Infrastructure.Mongo;
using TelemetryHub.Infrastructure.Postgres;
using TelemetryHub.Worker.Configuration;

namespace TelemetryHub.Worker;

public sealed class TelemetryConsumerService : BackgroundService
{
    private readonly ILogger<TelemetryConsumerService> _logger;
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly ITelemetryRawRepository _rawRepo;
    private readonly ITelemetryAggregateRepository _aggRepo;
    private readonly string _queueName;

    public TelemetryConsumerService(
        ILogger<TelemetryConsumerService> logger,
        IOptions<RabbitMqOptions> rabbitMqOptions,
        IOptions<MongoOptions> mongoOptions,
        IOptions<PostgresOptions> postgresOptions)
    {
        _logger = logger;

        var rmq = rabbitMqOptions.Value;
        if (string.IsNullOrWhiteSpace(rmq.HostName))
        {
            throw new InvalidOperationException("RabbitMq:HostName não pode ser vazio.");
        }

        _queueName = rmq.Queue;

        var factory = new ConnectionFactory
        {
            HostName = rmq.HostName,
            Port = rmq.Port,
            UserName = rmq.UserName,
            Password = rmq.Password,
            DispatchConsumersAsync = true
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
        _channel.QueueDeclare(queue: _queueName, durable: true, exclusive: false, autoDelete: false);

        // Validate and configure MongoDB
        var mongo = mongoOptions.Value;
        if (string.IsNullOrWhiteSpace(mongo.ConnectionString))
        {
            throw new InvalidOperationException("Mongo:ConnectionString não pode ser vazio.");
        }

        _rawRepo = new MongoTelemetryRawRepository(mongo.ConnectionString, mongo.Database, mongo.Collection);

        var pg = postgresOptions.Value;
        if (string.IsNullOrWhiteSpace(pg.ConnectionString))
        {
            throw new InvalidOperationException("Postgres:ConnectionString não pode ser vazio.");
        }

        _aggRepo = new PostgresTelemetryAggregateRepository(pg.ConnectionString);

        _logger.LogInformation(
            "TelemetryConsumerService configurado. Queue: {Queue}, Mongo: {MongoDb}, Postgres: {PostgresDb}",
            _queueName, mongo.Database, pg.ConnectionString.Split(';').FirstOrDefault(s => s.Contains("Database=")) ?? "telemetryhub");
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += async (_, ea) =>
        {
            var deliveryTag = ea.DeliveryTag;
            try
            {
                var json = Encoding.UTF8.GetString(ea.Body.ToArray());
                var dto = JsonSerializer.Deserialize<TelemetryDto>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (dto is null)
                {
                    _logger.LogWarning("Mensagem inválida: JSON não pôde ser deserializado. DeliveryTag: {DeliveryTag}", deliveryTag);
                    _channel.BasicAck(deliveryTag, multiple: false);
                    return;
                }

                if (string.IsNullOrWhiteSpace(dto.DeviceId))
                {
                    _logger.LogWarning("Mensagem inválida: DeviceId é obrigatório. DeliveryTag: {DeliveryTag}", deliveryTag);
                    _channel.BasicAck(deliveryTag, multiple: false);
                    return;
                }

                if (string.IsNullOrWhiteSpace(dto.Metric))
                {
                    _logger.LogWarning("Mensagem inválida: Metric é obrigatório. DeliveryTag: {DeliveryTag}", deliveryTag);
                    _channel.BasicAck(deliveryTag, multiple: false);
                    return;
                }

                var point = TelemetryPoint.Create(
                    dto.EventId ?? Guid.NewGuid().ToString("N"),
                    dto.DeviceId,
                    dto.Metric,
                    dto.Timestamp ?? DateTimeOffset.UtcNow,
                    dto.Value);

                await _rawRepo.AppendAsync(point, stoppingToken);
                await UpdateAggregatesAsync(point, stoppingToken);

                _channel.BasicAck(deliveryTag, multiple: false);
                _logger.LogDebug("Telemetria processada: {DeviceId}/{Metric} = {Value} @ {Timestamp}",
                    point.DeviceId, point.Metric, point.Value, point.Timestamp);
            }
            catch (ArgumentException argEx)
            {
                _logger.LogWarning(argEx, "Erro de validação ao processar mensagem. DeliveryTag: {DeliveryTag}", deliveryTag);
                _channel.BasicAck(deliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao processar mensagem. DeliveryTag: {DeliveryTag}", deliveryTag);
                _channel.BasicNack(deliveryTag, multiple: false, requeue: true);
            }
        };

        _channel.BasicQos(0, 50, false);
        _channel.BasicConsume(_queueName, autoAck: false, consumer);

        _logger.LogInformation("TelemetryConsumerService iniciado. Fila: {Queue}", _queueName);
        return Task.CompletedTask;
    }

    public override void Dispose()
    {
        _channel?.Close();
        _channel?.Dispose();
        _connection?.Close();
        _connection?.Dispose();
        base.Dispose();
    }

    private async Task UpdateAggregatesAsync(TelemetryPoint p, CancellationToken ct)
    {
        var current = await _aggRepo.GetCurrentAsync(p.DeviceId, p.Metric, ct);
        var updated = current is null
            ? new CurrentMetricAggregate(p.DeviceId, p.Metric, p.Timestamp, p.Value, 1)
            : new CurrentMetricAggregate(p.DeviceId, p.Metric, p.Timestamp, p.Value, current.SampleCount + 1);

        await _aggRepo.UpsertCurrentAsync(updated, ct);

        var bucketStart = new DateTimeOffset(p.Timestamp.UtcDateTime.Date.AddHours(p.Timestamp.UtcDateTime.Hour), TimeSpan.Zero);
        var bucketEnd = bucketStart.AddHours(1);
        var buckets = await _aggRepo.GetRollupAsync(p.DeviceId, p.Metric, bucketStart, bucketEnd, RollupGranularity.Hour, ct);
        var existing = buckets.FirstOrDefault();
        var rollup = existing is null
            ? new TelemetryRollupBucket(p.DeviceId, p.Metric, bucketStart, bucketEnd, RollupGranularity.Hour, 1, p.Value, p.Value, p.Value)
            : new TelemetryRollupBucket(p.DeviceId, p.Metric, bucketStart, bucketEnd, RollupGranularity.Hour,
                existing.Count + 1,
                Math.Min(existing.Min, p.Value),
                Math.Max(existing.Max, p.Value),
                existing.Sum + p.Value);

        await _aggRepo.UpsertRollupAsync(rollup, ct);
    }

    private sealed record TelemetryDto(string? EventId, string DeviceId, string Metric, DateTimeOffset? Timestamp, double Value);
}


