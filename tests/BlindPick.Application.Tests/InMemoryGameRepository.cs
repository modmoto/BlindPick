using BlindPick.Application.Ports;
using BlindPick.Domain.Games;

namespace BlindPick.Application.Tests;

internal sealed class InMemoryGameRepository : IGameRepository
{
    private readonly Dictionary<Guid, Game> _games = [];

    public Task AddAsync(Game game, CancellationToken ct = default)
    {
        _games[game.Id] = game;
        return Task.CompletedTask;
    }

    public Task<Game?> FindAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(_games.TryGetValue(id, out var g)
            ? Copy(g, g.Version)
            : null);

    public Task<IReadOnlyList<Game>> FindByUserAsync(string userId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Game>>([.. _games.Values.Where(g => g.Players.Any(p => p.UserId == userId))
            .OrderByDescending(g => g.CreatedAt).Select(g => Copy(g, g.Version))]);

    public Task SaveAsync(Game game, CancellationToken ct = default)
    {
        _games[game.Id] = Copy(game, game.Version + 1);
        return Task.CompletedTask;
    }

    public Task<long> DeleteAnonymousCreatedBeforeAsync(DateTimeOffset cutoff, CancellationToken ct = default)
    {
        var old = _games.Values.Where(g => g.CreatedAt < cutoff && g.Players.All(p => p.UserId is null)).Select(g => g.Id).ToList();
        foreach (var id in old) _games.Remove(id);
        return Task.FromResult((long)old.Count);
    }

    private static Game Copy(Game g, int version) => Game.Restore(g.Id, g.CreatedAt, version,
        g.Players.Select(p => new Player(p.Token, p.ListA, p.ListB, p.Pick, p.UserId)));
}
