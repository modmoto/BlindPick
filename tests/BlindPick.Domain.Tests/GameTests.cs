using BlindPick.Domain.Common;
using BlindPick.Domain.Games;

namespace BlindPick.Domain.Tests;

public class GameTests
{
    private const string A = "aaaaaaaaaaaaaaaaaaaa";
    private const string B = "bbbbbbbbbbbbbbbbbbbb";

    private static Game NewGame() => Game.Create(DateTimeOffset.UtcNow);

    private static Game NewGameWithBoth()
    {
        var game = NewGame();
        game.Join(A);
        game.Join(B);
        return game;
    }

    [Fact]
    public void Third_person_cannot_join()
    {
        var game = NewGame();
        game.Join(A);
        game.Join(B);

        Assert.Throws<DomainException>(() => game.Join("cccccccccccccccccccc"));
    }

    [Fact]
    public void Joining_again_keeps_the_seat()
    {
        var game = NewGame();
        game.Join(A);
        game.Join(A);

        Assert.Single(game.Players);
    }

    [Fact]
    public void Opponent_pick_stays_hidden_until_both_picked()
    {
        var game = NewGameWithBoth();
        game.Save(A, "mine", "", Side.A);
        game.Save(B, "their a", "their b", null);

        var view = game.ViewFor(A);
        Assert.True(view.HasChosen);
        Assert.False(view.OpponentHasChosen);
        Assert.Null(view.OpponentList);
        Assert.Null(game.ViewFor(B).OpponentList);
    }

    [Fact]
    public void Only_the_picked_lists_are_revealed()
    {
        var game = NewGameWithBoth();
        game.Save(A, " first ", "not picked", Side.A);
        game.Save(B, "not picked either", "second", Side.B);

        Assert.Equal("second", game.ViewFor(A).OpponentList);
        Assert.Equal("first", game.ViewFor(B).OpponentList);
        Assert.Equal("first", game.ViewFor(A).MyList);
    }

    [Fact]
    public void Lists_are_kept_for_coming_back()
    {
        var game = NewGameWithBoth();
        game.Save(A, "one", "two", null);

        var view = game.ViewFor(A);
        Assert.Equal(("one", "two", false), (view.ListA, view.ListB, view.HasChosen));
    }

    [Fact]
    public void Pick_can_be_switched_and_taken_back_until_the_opponent_picked()
    {
        var game = NewGameWithBoth();
        game.Save(A, "one", "two", Side.A);
        game.Save(A, "one", "two", Side.B);
        Assert.Equal("two", game.ViewFor(A).MyList);

        game.Save(A, "one", "two edited", null);
        Assert.False(game.ViewFor(A).HasChosen);
    }

    [Fact]
    public void Nothing_changes_once_both_picked()
    {
        var game = NewGameWithBoth();
        game.Save(A, "one", "", Side.A);
        game.Save(B, "other", "", Side.A);

        Assert.Throws<DomainException>(() => game.Save(A, "two", "", Side.A));
        Assert.Throws<DomainException>(() => game.Save(A, "one", "", null));
    }

    [Fact]
    public void An_empty_list_can_be_picked()
    {
        var game = NewGameWithBoth();
        game.Save(A, null, "other", Side.A);
        game.Save(B, "x", "", Side.B);

        var view = game.ViewFor(B);
        Assert.Equal((Side.A, ""), (view.OpponentPick, view.OpponentList));
    }

    [Fact]
    public void Stranger_sees_nothing_and_cannot_choose()
    {
        var game = NewGame();
        game.Join(A);

        Assert.False(game.ViewFor(B).IsPlayer);
        Assert.Throws<DomainException>(() => game.Save(B, "x", "", Side.A));
    }

    [Fact]
    public void Short_token_is_refused() =>
        Assert.Throws<DomainException>(() => NewGame().Join("short"));
}
