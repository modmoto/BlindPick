using BlindPick.Domain.Common;
using BlindPick.Domain.Games;

namespace BlindPick.Domain.Tests;

public class GameTests
{
    private const string A = "aaaaaaaaaaaaaaaaaaaa";
    private const string B = "bbbbbbbbbbbbbbbbbbbb";

    private static Game NewGame() => Game.Create(DateTimeOffset.UtcNow);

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
    public void Opponent_list_stays_hidden_until_both_chose()
    {
        var game = NewGame();
        game.Join(A);
        game.Join(B);
        game.Choose(A, "mine");

        var view = game.ViewFor(A);
        Assert.True(view.HasChosen);
        Assert.False(view.OpponentHasChosen);
        Assert.Null(view.OpponentList);
        Assert.Null(game.ViewFor(B).OpponentList);
    }

    [Fact]
    public void Both_lists_are_revealed_once_both_chose()
    {
        var game = NewGame();
        game.Join(A);
        game.Join(B);
        game.Choose(A, " first ");
        game.Choose(B, "second");

        Assert.Equal("second", game.ViewFor(A).OpponentList);
        Assert.Equal("first", game.ViewFor(B).OpponentList);
        Assert.Equal("first", game.ViewFor(A).MyList);
    }

    [Fact]
    public void Choice_can_be_switched_until_the_opponent_chose()
    {
        var game = NewGame();
        game.Join(A);
        game.Join(B);
        game.Choose(A, "one");
        game.Choose(A, "two");

        Assert.Equal("two", game.ViewFor(A).MyList);
    }

    [Fact]
    public void Withdrawn_pick_is_gone()
    {
        var game = NewGame();
        game.Join(A);
        game.Choose(A, "one");
        game.Withdraw(A);

        Assert.False(game.ViewFor(A).HasChosen);
    }

    [Fact]
    public void Pick_cannot_be_withdrawn_once_both_chose()
    {
        var game = NewGame();
        game.Join(A);
        game.Join(B);
        game.Choose(A, "one");
        game.Choose(B, "other");

        Assert.Throws<DomainException>(() => game.Withdraw(A));
    }

    [Fact]
    public void Choice_is_locked_once_both_chose()
    {
        var game = NewGame();
        game.Join(A);
        game.Join(B);
        game.Choose(A, "one");
        game.Choose(B, "other");

        Assert.Throws<DomainException>(() => game.Choose(A, "two"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Empty_list_is_refused(string? list)
    {
        var game = NewGame();
        game.Join(A);

        Assert.Throws<DomainException>(() => game.Choose(A, list));
    }

    [Fact]
    public void Stranger_sees_nothing_and_cannot_choose()
    {
        var game = NewGame();
        game.Join(A);

        Assert.False(game.ViewFor(B).IsPlayer);
        Assert.Throws<DomainException>(() => game.Choose(B, "x"));
    }

    [Fact]
    public void Short_token_is_refused() =>
        Assert.Throws<DomainException>(() => NewGame().Join("short"));
}
