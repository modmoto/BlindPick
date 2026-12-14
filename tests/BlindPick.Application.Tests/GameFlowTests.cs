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
        var save = new SubmitDraft(_games);

        await save.ExecuteAsync(id, A, "left", "", Side.A, 0, Ct);
        var view = await save.ExecuteAsync(id, B, "", "right", Side.B, 0, Ct);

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

    private async Task<Guid> StartAsync()
    {
        var id = await new CreateGame(_games, new SystemClock()).ExecuteAsync(Ct);
        await new JoinGame(_games).ExecuteAsync(id, A, Ct);
        return id;
    }

    [Fact]
    public async Task Rejoining_does_not_write()
    {
        var id = await StartAsync();
        await new JoinGame(_games).ExecuteAsync(id, A, Ct);
        Assert.Equal(1, _games.Attempts);
    }

    [Fact]
    public async Task Simultaneous_picks_replay_against_latest_game()
    {
        var id = await StartAsync();
        await new JoinGame(_games).ExecuteAsync(id, B, Ct);
        _games.BeforeSave = other => other.Choose(B, Side.B);
        var view = await new SubmitDraft(_games).ExecuteAsync(id, A, "mine", "", Side.A, 0, Ct);
        Assert.Equal(Side.B, view.OpponentPick);
        Assert.Equal("mine", view.MyList);
    }

    [Fact]
    public async Task Losing_last_seat_race_rechecks_capacity()
    {
        var id = await StartAsync();
        _games.BeforeSave = other => other.Join(B);
        await Assert.ThrowsAsync<DomainException>(() =>
            new JoinGame(_games).ExecuteAsync(id, "cccccccccccccccc", Ct));
    }

    [Fact]
    public async Task Concurrent_change_in_another_tab_cannot_be_overwritten()
    {
        var id = await StartAsync();
        _games.BeforeSave = other => other.Choose(A, Side.B);
        await Assert.ThrowsAsync<StaleDraftException>(() =>
            new SubmitDraft(_games).ExecuteAsync(id, A, "", "", Side.A, 0, Ct));
        Assert.Equal(Side.B, (await _games.FindAsync(id, Ct))!.ViewFor(A).Pick);
    }

    [Fact]
    public async Task Duplicate_after_lost_response_is_safe_even_after_reveal()
    {
        var id = await StartAsync();
        await new JoinGame(_games).ExecuteAsync(id, B, Ct);
        var submit = new SubmitDraft(_games);
        await submit.ExecuteAsync(id, A, "mine", "", Side.A, 0, Ct);
        await submit.ExecuteAsync(id, B, "", "theirs", Side.B, 0, Ct);
        var duplicate = await submit.ExecuteAsync(id, A, "mine", "", Side.A, 0, Ct);
        Assert.Equal("theirs", duplicate.OpponentList);
        Assert.Equal(4, _games.Attempts);
    }

    [Fact]
    public async Task Withdrawal_blocks_an_earlier_delayed_pick()
    {
        var id = await StartAsync();
        var submit = new SubmitDraft(_games);
        await submit.ExecuteAsync(id, A, "", "", null, 0, Ct);
        await Assert.ThrowsAsync<StaleDraftException>(() => submit.ExecuteAsync(id, A, "", "", Side.A, 0, Ct));
    }

    [Fact]
    public async Task Contention_stops_after_five_attempts()
    {
        var id = await StartAsync();
        _games.AlwaysConflict = true;
        await Assert.ThrowsAsync<ConcurrentUpdateException>(() => new JoinGame(_games).ExecuteAsync(id, B, Ct));
        Assert.Equal(6, _games.Attempts);
    }
}
