using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

namespace BlindPick.Adapters.Mongo;

public sealed class MongoOptions
{
    public string ConnectionString { get; set; } = "mongodb://localhost:27017";
    public string Database { get; set; } = "blindpick";
}

internal sealed class MongoContext
{
    static MongoContext() => BsonSerializer.TryRegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));

    public MongoContext(MongoOptions options)
    {
        var db = new MongoClient(options.ConnectionString).GetDatabase(options.Database);
        Games = db.GetCollection<GameDoc>("games");
    }

    public IMongoCollection<GameDoc> Games { get; }

    public async Task EnsureIndexesAsync()
    {
        var lifetime = TimeSpan.FromDays(30);
        try
        {
            await Games.Indexes.CreateOneAsync(new CreateIndexModel<GameDoc>(
                Builders<GameDoc>.IndexKeys.Ascending(d => d.CreatedAt),
                new CreateIndexOptions { ExpireAfter = lifetime }));
        }
        catch (MongoCommandException e) when (e.Code == 85)
        {
            // Convert the original non-TTL index in place on existing installations.
            await Games.Database.RunCommandAsync<BsonDocument>(new BsonDocument
            {
                { "collMod", Games.CollectionNamespace.CollectionName },
                { "index", new BsonDocument
                    {
                        { "name", "CreatedAt_1" },
                        { "expireAfterSeconds", (int)lifetime.TotalSeconds }
                    }
                }
            });
        }
    }
}
