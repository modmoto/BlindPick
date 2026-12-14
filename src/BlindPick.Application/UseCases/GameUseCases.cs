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

public sealed class StaleDraftException : Exception;
public sealed class GameMissingException : Exception;

public sealed class SubmitDraft(IGameRepository games)
{
    public Task<PlayerView> ExecuteAsync(Guid id, string? token, string? listA, string? listB, Side? pick,
        long revision, CancellationToken ct = default) =>
        GameUpdate.RunAsync(games, id, game =>
        {
            var current = game.ViewFor(token);
            if (!current.IsPlayer) throw new DomainException("You are not a player of this game.");
            var edited = current.ListA != (listA ?? "") || current.ListB != (listB ?? "");
            // A retry can arrive after reveal. A fresh withdrawal must still fence off delayed picks.
            var alreadyApplied = !edited && current.Pick == pick;
            if (alreadyApplied && (current.Revision != revision || game.IsRevealed)) return false;
            if (current.Revision != revision) throw new StaleDraftException();

            if (edited) game.UpdateLists(token!, listA, listB);
            if (pick is { } side) game.Choose(token!, side);
            else if (!edited) game.WithdrawChoice(token!);
            return true;
        }, token, ct);
}

public sealed class GetGame(IGameRepository games)
{
    public async Task<PlayerView?> ExecuteAsync(Guid id, string? token, CancellationToken ct = default) =>
        (await games.FindAsync(id, ct))?.ViewFor(token);
}

internal static class GameUpdate
{
    private const int Attempts = 5;

    /// <summary>Two players may write at the same moment: reload and try again when the game changed meanwhile.</summary>
    public static async Task<PlayerView> RunAsync(IGameRepository games, Guid id, Func<Game, bool> change, string? token,
        CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            var game = await games.FindAsync(id, ct) ?? throw new GameMissingException();
            if (!change(game)) return game.ViewFor(token);
            try
            {
                await games.SaveAsync(game, ct);
                return game.ViewFor(token);
            }
            catch (ConcurrentUpdateException) when (attempt < Attempts) { }
        }
    }
}
