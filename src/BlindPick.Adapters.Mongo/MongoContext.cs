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
        await Games.Indexes.CreateOneAsync(
            new CreateIndexModel<GameDoc>(Builders<GameDoc>.IndexKeys.Ascending("Players.UserId")));
        try
        {
            await Games.Indexes.CreateOneAsync(
                new CreateIndexModel<GameDoc>(Builders<GameDoc>.IndexKeys.Ascending(d => d.CreatedAt)));
        }
        catch (MongoCommandException e) when (e.Code is 85 or 86)
        {
            // an expiring index of the same name already exists, keep it
        }
    }
}
