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
        game.UpdateLists(A, "mine", "");
        game.Choose(A, Side.A);
        game.UpdateLists(B, "their a", "their b");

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
        game.UpdateLists(A, " first ", "not picked");
        game.Choose(A, Side.A);
        game.UpdateLists(B, "not picked either", "second");
        game.Choose(B, Side.B);

        Assert.Equal("second", game.ViewFor(A).OpponentList);
        Assert.Equal("first", game.ViewFor(B).OpponentList);
        Assert.Equal("first", game.ViewFor(A).MyList);
    }

    [Fact]
    public void Lists_are_kept_for_coming_back()
    {
        var game = NewGameWithBoth();
        game.UpdateLists(A, "one", "two");

        var view = game.ViewFor(A);
        Assert.Equal(("one", "two", false), (view.ListA, view.ListB, view.HasChosen));
    }

    [Fact]
    public void Pick_can_be_switched_and_taken_back_until_the_opponent_picked()
    {
        var game = NewGameWithBoth();
        game.UpdateLists(A, "one", "two");
        game.Choose(A, Side.A);
        game.Choose(A, Side.B);
        Assert.Equal("two", game.ViewFor(A).MyList);

        game.UpdateLists(A, "one", "two edited");
        Assert.False(game.ViewFor(A).HasChosen);
    }

    [Fact]
    public void Nothing_changes_once_both_picked()
    {
        var game = NewGameWithBoth();
        game.UpdateLists(A, "one", "");
        game.Choose(A, Side.A);
        game.UpdateLists(B, "other", "");
        game.Choose(B, Side.A);

        Assert.Throws<DomainException>(() => game.UpdateLists(A, "two", ""));
        Assert.Throws<DomainException>(() => game.WithdrawChoice(A));
    }

    [Fact]
    public void An_empty_list_can_be_picked()
    {
        var game = NewGameWithBoth();
        game.UpdateLists(A, null, "other");
        game.Choose(A, Side.A);
        game.UpdateLists(B, "x", "");
        game.Choose(B, Side.B);

        var view = game.ViewFor(B);
        Assert.Equal((Side.A, ""), (view.OpponentPick, view.OpponentList));
    }

    [Fact]
    public void Stranger_sees_nothing_and_cannot_choose()
    {
        var game = NewGame();
        game.Join(A);

        Assert.False(game.ViewFor(B).IsPlayer);
        Assert.Throws<DomainException>(() => game.Choose(B, Side.A));
    }

    [Fact]
    public void Short_token_is_refused() =>
        Assert.Throws<DomainException>(() => NewGame().Join("short"));

    [Fact]
    public void Invalid_change_leaves_previous_choice_intact()
    {
        var game = NewGameWithBoth();
        game.Choose(A, Side.A);
        var before = game.ViewFor(A);
        Assert.Throws<DomainException>(() => game.Choose(A, (Side)3));
        Assert.Throws<DomainException>(() => game.UpdateLists(A, "", new string('x', Game.MaxListLength + 1)));
        Assert.Equal(before, game.ViewFor(A));
    }

    [Fact]
    public void Restore_rejects_duplicate_or_excess_seats()
    {
        var player = new Player(A);
        Assert.Throws<DomainException>(() => Game.Restore(Guid.NewGuid(), DateTimeOffset.UtcNow, 0, [player, player]));
        Assert.Throws<DomainException>(() => Game.Restore(Guid.NewGuid(), DateTimeOffset.UtcNow, 0,
            [player, new Player(B), new Player("cccccccccccccccc")]));
    }

    [Fact]
    public void Seats_cannot_be_changed_outside_game()
    {
        var game = NewGameWithBoth();
        Assert.Throws<NotSupportedException>(() => ((IList<Player>)game.Players).Clear());
    }
}
