using BlindPick.Application.Ports;
using BlindPick.Application.UseCases;
using BlindPick.Domain.Common;
using BlindPick.Domain.Games;

namespace BlindPick.Application.Tests;

public class GameFlowTests
{
    private const string A = "aaaaaaaaaaaaaaaaaaaa";
    private const string B = "bbbbbbbbbbbbbbbbbbbb";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private readonly InMemoryGameRepository _games = new();

    [Fact]
    public async Task Full_game_reveals_both_lists()
    {
        var id = await new CreateGame(_games, new SystemClock()).ExecuteAsync(Ct);
        var join = new JoinGame(_games);
        await join.ExecuteAsync(id, A, Ct);
        await join.ExecuteAsync(id, B, Ct);
        var save = new SaveLists(_games);

        await save.ExecuteAsync(id, A, "left", "", Side.A, Ct);
        var view = await save.ExecuteAsync(id, B, "", "right", Side.B, Ct);

        Assert.Equal("left", view.OpponentList);
    }

    [Fact]
    public async Task Third_player_is_refused()
    {
        var id = await new CreateGame(_games, new SystemClock()).ExecuteAsync(Ct);
        var join = new JoinGame(_games);
        await join.ExecuteAsync(id, A, Ct);
        await join.ExecuteAsync(id, B, Ct);

        await Assert.ThrowsAsync<DomainException>(() => join.ExecuteAsync(id, "cccccccccccccccccccc", Ct));
    }

    [Fact]
    public async Task Unknown_game_has_no_view() =>
        Assert.Null(await new GetGame(_games).ExecuteAsync(Guid.NewGuid(), A, Ct));

    [Fact]
    public async Task Cleanup_deletes_only_old_games()
    {
        var clock = new FixedClock(DateTimeOffset.UtcNow - TimeSpan.FromDays(40));
        var oldId = await new CreateGame(_games, clock).ExecuteAsync(Ct);
        var freshId = await new CreateGame(_games, new SystemClock()).ExecuteAsync(Ct);

        await new CleanupGames(_games, new SystemClock()).ExecuteAsync(Ct);

        Assert.Null(await _games.FindAsync(oldId, Ct));
        Assert.NotNull(await _games.FindAsync(freshId, Ct));
    }

    private sealed class FixedClock(DateTimeOffset now) : IClock
    {
        public DateTimeOffset Now => now;
    }
}
