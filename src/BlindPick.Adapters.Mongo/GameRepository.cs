using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using BlindPick.Application.Ports;
using BlindPick.Domain.Games;

namespace BlindPick.Adapters.Mongo;

// games stored by an older version have other fields
[BsonIgnoreExtraElements]
internal sealed class PlayerDoc
{
    public string Token { get; set; } = "";
    public string ListA { get; set; } = "";
    public string ListB { get; set; } = "";
    public Side? Pick { get; set; }
    public string? UserId { get; set; }
}

internal sealed class GameDoc
{
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public int Version { get; set; }
    public List<PlayerDoc> Players { get; set; } = [];
}

internal sealed class GameRepository(MongoContext context) : IGameRepository
{
    public Task AddAsync(Game game, CancellationToken ct = default) =>
        context.Games.InsertOneAsync(ToDoc(game, game.Version), cancellationToken: ct);

    public async Task<Game?> FindAsync(Guid id, CancellationToken ct = default)
    {
        var doc = await context.Games.Find(d => d.Id == id).FirstOrDefaultAsync(ct);
        return doc is null ? null : ToGame(doc);
    }

    public async Task<IReadOnlyList<Game>> FindByUserAsync(string userId, CancellationToken ct = default) =>
        [.. (await context.Games.Find(d => d.Players.Any(p => p.UserId == userId))
            .SortByDescending(d => d.CreatedAt).ToListAsync(ct)).Select(ToGame)];

    public async Task SaveAsync(Game game, CancellationToken ct = default)
    {
        var result = await context.Games.ReplaceOneAsync(d => d.Id == game.Id && d.Version == game.Version,
            ToDoc(game, game.Version + 1), cancellationToken: ct);
        if (result.MatchedCount == 0) throw new ConcurrentUpdateException();
    }

    public async Task<long> DeleteAnonymousCreatedBeforeAsync(DateTimeOffset cutoff, CancellationToken ct = default) =>
        (await context.Games.DeleteManyAsync(
            d => d.CreatedAt < cutoff.UtcDateTime && !d.Players.Any(p => p.UserId != null), ct)).DeletedCount;

    private static Game ToGame(GameDoc doc) =>
        Game.Restore(doc.Id, new DateTimeOffset(doc.CreatedAt, TimeSpan.Zero), doc.Version,
            doc.Players.Select(p => new Player(p.Token, p.ListA, p.ListB, p.Pick, p.UserId)));

    private static GameDoc ToDoc(Game game, int version) => new()
    {
        Id = game.Id,
        CreatedAt = game.CreatedAt.UtcDateTime,
        Version = version,
        Players = [.. game.Players.Select(p => new PlayerDoc { Token = p.Token, ListA = p.ListA, ListB = p.ListB, Pick = p.Pick, UserId = p.UserId })],
    };
}
