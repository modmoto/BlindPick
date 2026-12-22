using BlindPick.Application.Ports;
using BlindPick.Domain.Common;
using BlindPick.Domain.Games;

namespace BlindPick.Application.UseCases;

public sealed class CreateGame(IGameRepository games, IClock clock)
{
    public async Task<Guid> ExecuteAsync(CancellationToken ct = default)
    {
        var game = Game.Create(clock.Now);
        await games.AddAsync(game, ct);
        return game.Id;
    }
}

public sealed class JoinGame(IGameRepository games)
{
    public Task<PlayerView> ExecuteAsync(Guid id, PlayerKey key, CancellationToken ct = default) =>
        GameUpdate.RunAsync(games, id, g => g.Join(key), key, ct);
}

public sealed class SaveLists(IGameRepository games)
{
    public Task<PlayerView> ExecuteAsync(Guid id, PlayerKey key, string? listA, string? listB, Side? pick,
        CancellationToken ct = default) =>
        GameUpdate.RunAsync(games, id, g => g.Save(key, listA, listB, pick), key, ct);
}

public sealed class GetGame(IGameRepository games)
{
    public async Task<PlayerView?> ExecuteAsync(Guid id, PlayerKey key, CancellationToken ct = default) =>
        (await games.FindAsync(id, ct))?.ViewFor(key);
}

public sealed record SavedPick(Guid Id, DateTimeOffset CreatedAt, PlayerView View);

/// <summary>The games an account has a seat in, newest first.</summary>
public sealed class GetMyPicks(IGameRepository games)
{
    public async Task<IReadOnlyList<SavedPick>> ExecuteAsync(string userId, CancellationToken ct = default) =>
        [.. (await games.FindByUserAsync(userId, ct))
            .Select(g => new SavedPick(g.Id, g.CreatedAt, g.ViewFor(new PlayerKey(null, userId))))];
}

/// <summary>Takes over the seats a browser holds anonymously, once its user has signed in.</summary>
public sealed class ClaimSeats(IGameRepository games)
{
    public async Task ExecuteAsync(string userId, IReadOnlyDictionary<Guid, string> tokens, CancellationToken ct = default)
    {
        foreach (var (id, token) in tokens)
        {
            var key = new PlayerKey(token, userId);
            if ((await games.FindAsync(id, ct))?.Claim(key) == true)
                await GameUpdate.RunAsync(games, id, g => g.Claim(key), key, ct);
        }
    }
}

/// <summary>Runs in the sync process: anonymous games older than a month are deleted.</summary>
public sealed class CleanupGames(IGameRepository games, IClock clock)
{
    public static readonly TimeSpan MaxAge = TimeSpan.FromDays(30);

    public Task<long> ExecuteAsync(CancellationToken ct = default) =>
        games.DeleteAnonymousCreatedBeforeAsync(clock.Now - MaxAge, ct);
}

public sealed class RequestCleanup(ISyncQueue queue)
{
    public void Execute() => queue.RequestCleanup();
}

internal static class GameUpdate
{
    private const int Attempts = 5;

    /// <summary>Two players may write at the same moment: reload and try again when the game changed meanwhile.</summary>
    public static async Task<PlayerView> RunAsync(IGameRepository games, Guid id, Action<Game> change, PlayerKey key,
        CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            var game = await games.FindAsync(id, ct) ?? throw new DomainException("This game does not exist.");
            change(game);
            try
            {
                await games.SaveAsync(game, ct);
                return game.ViewFor(key);
            }
            catch (ConcurrentUpdateException) when (attempt < Attempts) { }
        }
    }
}
