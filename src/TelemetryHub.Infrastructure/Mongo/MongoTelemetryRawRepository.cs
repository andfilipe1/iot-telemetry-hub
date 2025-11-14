using MongoDB.Bson;
using MongoDB.Driver;
using TelemetryHub.Domain.Abstractions;
using TelemetryHub.Domain.Common;
using TelemetryHub.Domain.Telemetry;

namespace TelemetryHub.Infrastructure.Mongo;

public sealed class MongoTelemetryRawRepository : ITelemetryRawRepository
{
    private readonly IMongoCollection<BsonDocument> _collection;

    public MongoTelemetryRawRepository(string connectionString, string database, string collection)
    {
        var client = new MongoClient(connectionString);
        var db = client.GetDatabase(database);
        _collection = db.GetCollection<BsonDocument>(collection);

        var indexKeys = Builders<BsonDocument>.IndexKeys
            .Ascending("deviceId").Ascending("metric").Ascending("eventId");
        var indexModel = new CreateIndexModel<BsonDocument>(indexKeys, new CreateIndexOptions { Unique = true, Name = "uq_device_metric_event" });
        _collection.Indexes.CreateOne(indexModel);

        var tsIndexKeys = Builders<BsonDocument>.IndexKeys
            .Ascending("deviceId").Ascending("metric").Ascending("timestamp");
        _collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(tsIndexKeys, new CreateIndexOptions { Name = "idx_device_metric_ts" }));
    }

    public async Task AppendAsync(TelemetryPoint telemetryPoint, CancellationToken cancellationToken = default)
    {
        var doc = new BsonDocument
        {
            { "eventId", telemetryPoint.EventId },
            { "deviceId", telemetryPoint.DeviceId },
            { "metric", telemetryPoint.Metric },
            { "timestamp", telemetryPoint.Timestamp.UtcDateTime },
            { "value", telemetryPoint.Value },
        };

        if (telemetryPoint.Metadata is { Count: > 0 })
        {
            var metaDoc = new BsonDocument(telemetryPoint.Metadata.Select(kv =>
                new BsonElement(kv.Key, kv.Value is null ? BsonNull.Value : new BsonString(kv.Value))));
            doc.Add("metadata", metaDoc);
        }

        try
        {
            await _collection.InsertOneAsync(doc, cancellationToken: cancellationToken);
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
        }
    }

    public async Task<PagedResult<TelemetryPoint>> QueryAsync(TelemetryQueryCriteria criteria, CancellationToken cancellationToken = default)
    {
        var filter = Builders<BsonDocument>.Filter.And(
            Builders<BsonDocument>.Filter.Eq("deviceId", criteria.DeviceId),
            Builders<BsonDocument>.Filter.Eq("metric", criteria.Metric),
            Builders<BsonDocument>.Filter.Gte("timestamp", criteria.Range.Start.UtcDateTime),
            Builders<BsonDocument>.Filter.Lt("timestamp", criteria.Range.End.UtcDateTime)
        );

        var find = _collection.Find(filter)
            .Sort(Builders<BsonDocument>.Sort.Ascending("timestamp"))
            .Skip(criteria.Pagination.Offset)
            .Limit(criteria.Pagination.PageSize);

        var docs = await find.ToListAsync(cancellationToken);
        var total = await _collection.CountDocumentsAsync(filter, cancellationToken: cancellationToken);

        var items = docs.Select(d => TelemetryPoint.Create(
            d["eventId"].AsString,
            d["deviceId"].AsString,
            d["metric"].AsString,
            DateTime.SpecifyKind(d["timestamp"].ToUniversalTime(), DateTimeKind.Utc),
            d["value"].ToDouble(),
            null
        )).ToArray();

        return new(items, total, criteria.Pagination);
    }
}


