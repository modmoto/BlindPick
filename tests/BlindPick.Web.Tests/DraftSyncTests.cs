using BlindPick.Contracts;
using BlindPick.Web.Features.Synchronization;

namespace BlindPick.Web.Tests;

public class DraftSyncTests
{
    private static readonly GameDto Initial = new(true, true, false, false, "", "", 0, null, 0, null, 0);
    private static readonly Draft First = new("A", "B", 1);
    private static readonly Draft Latest = First with { Pick = 2 };
    private static readonly GameDto Saved = Initial with { ListA = "A", ListB = "B", Pick = 1, Revision = 2, HasChosen = true };

    [Fact]
    public void Lost_response_is_confirmed_by_rejoining()
    {
        var sync = new DraftSync();
        sync.Start(Saved, new(First, 0, First));
        Assert.Null(sync.Pending);
    }

    [Fact]
    public void Typing_during_save_keeps_newer_draft()
    {
        var sync = new DraftSync();
        sync.Start(Initial, null);
        sync.Edit(First);
        sync.Begin();
        sync.Edit(Latest);
        sync.Observe(Saved);
        Assert.Equal(new PendingDraft(Latest, 2), sync.Pending);
        Assert.False(sync.Conflict);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Another_tab_requires_explicit_resolution(bool keepLocal)
    {
        var sync = new DraftSync();
        sync.Start(Saved, new(Latest, 0));
        Assert.True(sync.Conflict);
        Assert.Throws<InvalidOperationException>(() => sync.Begin());
        sync.Resolve(keepLocal);
        Assert.Equal(keepLocal ? new PendingDraft(Latest, 2) : null, sync.Pending);
    }

    [Fact]
    public void Reveal_never_discards_unconfirmed_changes()
    {
        var sync = new DraftSync();
        sync.Start(Saved with { OpponentList = "" }, new(Latest, 2));
        Assert.Equal(Latest, sync.Pending?.Latest);
        Assert.Throws<InvalidOperationException>(() => sync.Begin());
    }

    [Fact]
    public void Unchanged_poll_does_not_confirm_a_pending_withdrawal()
    {
        var sync = new DraftSync();
        sync.Start(Initial, new(Draft.From(Initial), 0, First));
        Assert.NotNull(sync.Pending);
    }
}
