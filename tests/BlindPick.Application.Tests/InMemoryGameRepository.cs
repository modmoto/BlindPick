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
            ? Game.Restore(g.Id, g.CreatedAt, g.Version, g.Players.Select(p => new Player(p.Token, p.ListA, p.ListB, p.Pick, p.Revision)))
            : null);

    public Action<Game>? BeforeSave { get; set; }
    public bool AlwaysConflict { get; set; }
    public int Attempts { get; private set; }

    public async Task SaveAsync(Game game, CancellationToken ct = default)
    {
        Attempts++;
        if (AlwaysConflict) throw new ConcurrentUpdateException();
        if (BeforeSave is { } concurrentChange)
        {
            BeforeSave = null;
            var other = (await FindAsync(game.Id, ct))!;
            concurrentChange(other);
            await SaveAsync(other, ct);
        }
        if (!_games.TryGetValue(game.Id, out var stored) || stored.Version != game.Version)
            throw new ConcurrentUpdateException();
        _games[game.Id] = Game.Restore(game.Id, game.CreatedAt, game.Version + 1,
            game.Players.Select(p => new Player(p.Token, p.ListA, p.ListB, p.Pick, p.Revision)));
    }
}
