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
            ? Game.Restore(g.Id, g.CreatedAt, g.Version, g.Players.Select(p => new Player(p.Token, p.ListA, p.ListB, p.Pick)))
            : null);

    public Task SaveAsync(Game game, CancellationToken ct = default)
    {
        _games[game.Id] = Game.Restore(game.Id, game.CreatedAt, game.Version + 1,
            game.Players.Select(p => new Player(p.Token, p.ListA, p.ListB, p.Pick)));
        return Task.CompletedTask;
    }

    public Task<long> DeleteCreatedBeforeAsync(DateTimeOffset cutoff, CancellationToken ct = default)
    {
        var old = _games.Values.Where(g => g.CreatedAt < cutoff).Select(g => g.Id).ToList();
        foreach (var id in old) _games.Remove(id);
        return Task.FromResult((long)old.Count);
    }
}
