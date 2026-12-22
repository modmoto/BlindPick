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
        game.Join(new(A));
        game.Join(new(B));
        return game;
    }

    [Fact]
    public void Third_person_cannot_join()
    {
        var game = NewGame();
        game.Join(new(A));
        game.Join(new(B));

        Assert.Throws<DomainException>(() => game.Join(new("cccccccccccccccccccc")));
    }

    [Fact]
    public void Joining_again_keeps_the_seat()
    {
        var game = NewGame();
        game.Join(new(A));
        game.Join(new(A));

        Assert.Single(game.Players);
    }

    [Fact]
    public void Opponent_pick_stays_hidden_until_both_picked()
    {
        var game = NewGameWithBoth();
        game.Save(new(A), "mine", "", Side.A);
        game.Save(new(B), "their a", "their b", null);

        var view = game.ViewFor(new(A));
        Assert.True(view.HasChosen);
        Assert.False(view.OpponentHasChosen);
        Assert.Null(view.OpponentList);
        Assert.Null(game.ViewFor(new(B)).OpponentList);
    }

    [Fact]
    public void Only_the_picked_lists_are_revealed()
    {
        var game = NewGameWithBoth();
        game.Save(new(A), " first ", "not picked", Side.A);
        game.Save(new(B), "not picked either", "second", Side.B);

        Assert.Equal("second", game.ViewFor(new(A)).OpponentList);
        Assert.Equal("first", game.ViewFor(new(B)).OpponentList);
        Assert.Equal("first", game.ViewFor(new(A)).MyList);
    }

    [Fact]
    public void Lists_are_kept_for_coming_back()
    {
        var game = NewGameWithBoth();
        game.Save(new(A), "one", "two", null);

        var view = game.ViewFor(new(A));
        Assert.Equal(("one", "two", false), (view.ListA, view.ListB, view.HasChosen));
    }

    [Fact]
    public void Pick_can_be_switched_and_taken_back_until_the_opponent_picked()
    {
        var game = NewGameWithBoth();
        game.Save(new(A), "one", "two", Side.A);
        game.Save(new(A), "one", "two", Side.B);
        Assert.Equal("two", game.ViewFor(new(A)).MyList);

        game.Save(new(A), "one", "two edited", null);
        Assert.False(game.ViewFor(new(A)).HasChosen);
    }

    [Fact]
    public void Nothing_changes_once_both_picked()
    {
        var game = NewGameWithBoth();
        game.Save(new(A), "one", "", Side.A);
        game.Save(new(B), "other", "", Side.A);

        Assert.Throws<DomainException>(() => game.Save(new(A), "two", "", Side.A));
        Assert.Throws<DomainException>(() => game.Save(new(A), "one", "", null));
    }

    [Fact]
    public void An_empty_list_can_be_picked()
    {
        var game = NewGameWithBoth();
        game.Save(new(A), null, "other", Side.A);
        game.Save(new(B), "x", "", Side.B);

        var view = game.ViewFor(new(B));
        Assert.Equal((Side.A, ""), (view.OpponentPick, view.OpponentList));
    }

    [Fact]
    public void Stranger_sees_nothing_and_cannot_choose()
    {
        var game = NewGame();
        game.Join(new(A));

        Assert.False(game.ViewFor(new(B)).IsPlayer);
        Assert.Throws<DomainException>(() => game.Save(new(B), "x", "", Side.A));
    }

    [Fact]
    public void Account_keeps_its_seat_on_another_device()
    {
        var game = NewGame();
        game.Join(new(A, "alice"));
        game.Join(new(B, "alice"));

        Assert.Single(game.Players);
        Assert.True(game.ViewFor(new(B, "alice")).IsPlayer);
        Assert.False(game.ViewFor(new(B)).IsPlayer);
    }

    [Fact]
    public void Another_account_cannot_use_the_seat_through_a_shared_browser()
    {
        var game = NewGame();
        game.Join(new(A, "alice"));

        Assert.False(game.ViewFor(new(A, "bob")).IsPlayer);
        Assert.True(game.ViewFor(new(A)).IsPlayer);
    }

    [Fact]
    public void Anonymous_seat_moves_to_the_account_after_signing_in()
    {
        var game = NewGame();
        game.Join(new(A));
        game.Join(new(A, "alice"));

        Assert.Equal("alice", Assert.Single(game.Players).UserId);
    }

    [Fact]
    public void Account_cannot_claim_both_seats_or_the_seat_of_another_account()
    {
        var game = NewGame();
        game.Join(new(A, "alice"));
        game.Join(new(B));

        Assert.False(game.Claim(new(B, "alice")));
        Assert.False(game.Claim(new(A, "bob")));
    }

    [Fact]
    public void Short_token_is_refused() =>
        Assert.Throws<DomainException>(() => NewGame().Join(new("short")));
}
