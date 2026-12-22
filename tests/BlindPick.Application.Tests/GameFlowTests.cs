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
        await join.ExecuteAsync(id, new(A), Ct);
        await join.ExecuteAsync(id, new(B), Ct);
        var save = new SaveLists(_games);

        await save.ExecuteAsync(id, new(A), "left", "", Side.A, Ct);
        var view = await save.ExecuteAsync(id, new(B), "", "right", Side.B, Ct);

        Assert.Equal("left", view.OpponentList);
    }

    [Fact]
    public async Task Third_player_is_refused()
    {
        var id = await new CreateGame(_games, new SystemClock()).ExecuteAsync(Ct);
        var join = new JoinGame(_games);
        await join.ExecuteAsync(id, new(A), Ct);
        await join.ExecuteAsync(id, new(B), Ct);

        await Assert.ThrowsAsync<DomainException>(() => join.ExecuteAsync(id, new("cccccccccccccccccccc"), Ct));
    }

    [Fact]
    public async Task Unknown_game_has_no_view() =>
        Assert.Null(await new GetGame(_games).ExecuteAsync(Guid.NewGuid(), new(A), Ct));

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

    [Fact]
    public async Task My_picks_holds_only_own_games_and_survives_the_cleanup()
    {
        var old = new FixedClock(DateTimeOffset.UtcNow - TimeSpan.FromDays(40));
        var mine = await new CreateGame(_games, old).ExecuteAsync(Ct);
        var other = await new CreateGame(_games, new SystemClock()).ExecuteAsync(Ct);
        await new JoinGame(_games).ExecuteAsync(mine, new(A, "alice"), Ct);
        await new JoinGame(_games).ExecuteAsync(other, new(B), Ct);

        await new CleanupGames(_games, new SystemClock()).ExecuteAsync(Ct);

        var pick = Assert.Single(await new GetMyPicks(_games).ExecuteAsync("alice", Ct));
        Assert.Equal(mine, pick.Id);
        Assert.True(pick.View.IsPlayer);
    }

    [Fact]
    public async Task Anonymous_picks_of_a_device_show_up_after_signing_in()
    {
        var id = await new CreateGame(_games, new SystemClock()).ExecuteAsync(Ct);
        await new JoinGame(_games).ExecuteAsync(id, new(A), Ct);

        await new ClaimSeats(_games).ExecuteAsync("alice",
            new Dictionary<Guid, string> { [id] = A, [Guid.NewGuid()] = B }, Ct);

        Assert.Equal(id, Assert.Single(await new GetMyPicks(_games).ExecuteAsync("alice", Ct)).Id);
    }

    private sealed class FixedClock(DateTimeOffset now) : IClock
    {
        public DateTimeOffset Now => now;
    }
}
