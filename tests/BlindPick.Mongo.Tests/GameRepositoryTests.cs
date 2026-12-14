using BlindPick.Adapters.Mongo;
using BlindPick.Application.Ports;
using BlindPick.Domain.Games;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;

namespace BlindPick.Mongo.Tests;

public class GameRepositoryTests
{
    private static string? Connection => Environment.GetEnvironmentVariable("BLINDPICK_TEST_MONGO");
    public static bool Enabled => !string.IsNullOrWhiteSpace(Connection);

    [Fact(Skip = "Set BLINDPICK_TEST_MONGO to a disposable MongoDB instance.", SkipUnless = nameof(Enabled))]
    public async Task Upgrade_preserves_games_and_rejects_stale_replacements()
    {
        var ct = TestContext.Current.CancellationToken;
        var name = $"blindpick_test_{Guid.NewGuid():N}";
        using var client = new MongoClient(Connection!);
        var games = client.GetDatabase(name).GetCollection<BsonDocument>("games");
        await using var services = new ServiceCollection()
            .AddMongo(new MongoOptions { ConnectionString = Connection!, Database = name }).BuildServiceProvider();
        try
        {
            await games.Indexes.CreateOneAsync(new CreateIndexModel<BsonDocument>(
                Builders<BsonDocument>.IndexKeys.Ascending("CreatedAt")), cancellationToken: ct);
            var repository = services.GetRequiredService<IGameRepository>();
            var game = Game.Create(DateTimeOffset.UtcNow);
            const string token = "aaaaaaaaaaaaaaaaaaaa";
            game.Join(token);
            await repository.AddAsync(game, ct);
            await services.EnsureMongoIndexesAsync();
            await services.EnsureMongoIndexesAsync();
            using var indexes = await games.Indexes.ListAsync(ct);
            var ttl = (await indexes.ToListAsync(ct)).Single(i => i["name"] == "CreatedAt_1");
            Assert.Equal(2592000, ttl["expireAfterSeconds"].ToInt32());

            var other = (await repository.FindAsync(game.Id, ct))!;
            game.Choose(token, Side.A);
            await repository.SaveAsync(game, ct);
            other.Choose(token, Side.B);
            await Assert.ThrowsAsync<ConcurrentUpdateException>(() => repository.SaveAsync(other, ct));
            var stored = (await repository.FindAsync(game.Id, ct))!.ViewFor(token);
            Assert.Equal(Side.A, stored.Pick);
            Assert.Equal(1, stored.Revision);
        }
        finally
        {
            await client.DropDatabaseAsync(name, CancellationToken.None);
        }
    }
}
