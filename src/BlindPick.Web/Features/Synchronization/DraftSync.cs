using BlindPick.Contracts;

namespace BlindPick.Web.Features.Synchronization;

public sealed record Draft(string ListA, string ListB, int Pick)
{
    public static Draft From(GameDto game) => new(game.ListA, game.ListB, game.Pick);
}

public sealed record PendingDraft(Draft Latest, long Revision, Draft? InFlight = null);

/// <summary>One writer per tab. Keep edits made during a request until their own acknowledgement.</summary>
public sealed class DraftSync
{
    public PendingDraft? Pending { get; private set; }
    public bool Conflict { get; private set; }
    public GameDto Game { get; private set; } = null!;

    public void Start(GameDto game, PendingDraft? stored)
    {
        Pending = stored;
        Observe(game);
    }

    public void Edit(Draft draft) =>
        Pending = Pending is null ? new(draft, Game.Revision) : Pending with { Latest = draft };

    public PendingDraft Begin()
    {
        if (Pending is null || Conflict || Game.OpponentList is not null)
            throw new InvalidOperationException();
        return Pending = Pending with { InFlight = Pending.Latest };
    }

    public void Observe(GameDto game)
    {
        Game = game;
        if (Pending is not { } draft) return;
        var server = Draft.From(game);
        if (game.Revision == draft.Revision && game.OpponentList is null) return;

        if (server == draft.Latest) Resolve(false);
        else if (server == draft.InFlight && game.OpponentList is null)
            Pending = new(draft.Latest, game.Revision);
        else Conflict = true;
    }

    public void Resolve(bool keepLocal)
    {
        Pending = keepLocal ? new(Pending!.Latest, Game.Revision) : null;
        Conflict = false;
    }
}
