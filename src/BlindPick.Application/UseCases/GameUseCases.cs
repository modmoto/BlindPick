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
    public Task<PlayerView> ExecuteAsync(Guid id, string? token, CancellationToken ct = default) =>
        GameUpdate.RunAsync(games, id, g => g.Join(token), token, ct);
}

public sealed class ChooseList(IGameRepository games)
{
    public Task<PlayerView> ExecuteAsync(Guid id, string? token, string? list, CancellationToken ct = default) =>
        GameUpdate.RunAsync(games, id, g => g.Choose(token, list), token, ct);
}

public sealed class WithdrawPick(IGameRepository games)
{
    public Task<PlayerView> ExecuteAsync(Guid id, string? token, CancellationToken ct = default) =>
        GameUpdate.RunAsync(games, id, g => g.Withdraw(token), token, ct);
}

public sealed class GetGame(IGameRepository games)
{
    public async Task<PlayerView?> ExecuteAsync(Guid id, string? token, CancellationToken ct = default) =>
        (await games.FindAsync(id, ct))?.ViewFor(token);
}

/// <summary>Runs in the sync process: games older than a month are deleted.</summary>
public sealed class CleanupGames(IGameRepository games, IClock clock)
{
    public static readonly TimeSpan MaxAge = TimeSpan.FromDays(30);

    public Task<long> ExecuteAsync(CancellationToken ct = default) =>
        games.DeleteCreatedBeforeAsync(clock.Now - MaxAge, ct);
}

public sealed class RequestCleanup(ISyncQueue queue)
{
    public void Execute() => queue.RequestCleanup();
}

internal static class GameUpdate
{
    private const int Attempts = 5;

    /// <summary>Two players may write at the same moment: reload and try again when the game changed meanwhile.</summary>
    public static async Task<PlayerView> RunAsync(IGameRepository games, Guid id, Action<Game> change, string? token,
        CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            var game = await games.FindAsync(id, ct) ?? throw new DomainException("This game does not exist.");
            change(game);
            try
            {
                await games.SaveAsync(game, ct);
                return game.ViewFor(token);
            }
            catch (ConcurrentUpdateException) when (attempt < Attempts) { }
        }
    }
}
