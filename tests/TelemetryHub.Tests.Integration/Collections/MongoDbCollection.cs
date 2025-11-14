using TelemetryHub.Tests.Integration.Fixtures;

namespace TelemetryHub.Tests.Integration.Collections;

[CollectionDefinition("MongoDb")]
public class MongoDbCollection : ICollectionFixture<MongoDbFixture>
{
}

