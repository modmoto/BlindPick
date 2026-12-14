using System.Security.Cryptography;
using System.Text;
using BlindPick.Domain.Common;

namespace BlindPick.Domain.Games;

public enum Side
{
    A = 1,
    B = 2,
}

/// <summary>What one participant may see of a game. The opponent's pick stays null until both have picked.</summary>
public sealed record PlayerView(bool IsPlayer, bool OpponentJoined, bool HasChosen, bool OpponentHasChosen,
    string ListA, string ListB, Side? Pick, Side? OpponentPick, string? OpponentList, long Revision = 0)
{
    public string? MyList => Pick switch { Side.A => ListA.Trim(), Side.B => ListB.Trim(), _ => null };
}

public sealed class PlayerToken
{
    public PlayerToken(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length < Game.MinTokenLength)
            throw new DomainException("Invalid player key.");
        Value = value;
    }

    public string Value { get; }

    public bool Matches(string token) => CryptographicOperations.FixedTimeEquals(
        Encoding.UTF8.GetBytes(Value), Encoding.UTF8.GetBytes(token));
}

public sealed record ArmyList
{
    public ArmyList(string? text)
    {
        Text = text ?? "";
        if (Text.Length > Game.MaxListLength)
            throw new DomainException($"A list has at most {Game.MaxListLength} characters.");
    }

    public string Text { get; }
}

public sealed class Player
{
    public Player(string token, string? listA = "", string? listB = "", Side? pick = null, long revision = 0)
    {
        Key = new PlayerToken(token);
        ListA = new ArmyList(listA).Text;
        ListB = new ArmyList(listB).Text;
        if (pick is { } side && !Enum.IsDefined(side)) throw new DomainException("Unknown list.");
        if (revision < 0) throw new DomainException("Invalid player revision.");
        Pick = pick;
        Revision = revision;
    }

    internal PlayerToken Key { get; }
    public string Token => Key.Value;
    public string ListA { get; }
    public string ListB { get; }
    public Side? Pick { get; }
    public long Revision { get; }
    public string? Picked => Pick switch { Side.A => ListA.Trim(), Side.B => ListB.Trim(), _ => null };
}

/// <summary>Two players each pick one list blindly and may switch until both have picked; then both picks are revealed.</summary>
public sealed class Game
{
    public const int MaxPlayers = 2;
    public const int MaxListLength = 2000;
    public const int MinTokenLength = 16;

    private readonly List<Player> _players;

    private Game(Guid id, DateTimeOffset createdAt, int version, List<Player> players) =>
        (Id, CreatedAt, Version, _players) = (id, createdAt, version, players);

    public Guid Id { get; }
    public DateTimeOffset CreatedAt { get; }
    public int Version { get; }
    public IReadOnlyList<Player> Players => _players.AsReadOnly();
    public bool IsRevealed => _players.Count == MaxPlayers && _players.All(p => p.Pick.HasValue);

    public static Game Create(DateTimeOffset now) => new(Guid.NewGuid(), now, 0, []);

    /// <summary>For the persistence adapter.</summary>
    public static Game Restore(Guid id, DateTimeOffset createdAt, int version, IEnumerable<Player> players)
    {
        var seats = players.ToList();
        if (id == Guid.Empty || version < 0 || seats.Count > MaxPlayers ||
            seats.Select(p => p.Token).Distinct().Count() != seats.Count)
            throw new DomainException("Invalid game state.");
        return new Game(id, createdAt, version, seats);
    }

    public bool Join(string? token)
    {
        var key = new PlayerToken(token);
        if (Find(key.Value) is not null) return false;
        if (_players.Count >= MaxPlayers) throw new DomainException("This game already has two players.");
        _players.Add(new Player(key.Value));
        return true;
    }

    public void UpdateLists(string token, string? listA, string? listB) =>
        Change(token, p => new Player(token, listA, listB, null, p.Revision + 1));

    public void Choose(string token, Side side) =>
        Change(token, p => new Player(token, p.ListA, p.ListB, side, p.Revision + 1));

    public void WithdrawChoice(string token) =>
        Change(token, p => new Player(token, p.ListA, p.ListB, null, p.Revision + 1));

    private void Change(string token, Func<Player, Player> change)
    {
        var player = Find(token) ?? throw new DomainException("You are not a player of this game.");
        if (IsRevealed) throw new DomainException("Both players have chosen, the picks are locked.");
        _players[_players.IndexOf(player)] = change(player);
    }

    public PlayerView ViewFor(string? token)
    {
        var me = string.IsNullOrEmpty(token) ? null : Find(token);
        if (me is null) return new PlayerView(false, _players.Count > 0, false, false, "", "", null, null, null);

        var other = _players.FirstOrDefault(p => p != me);
        return new PlayerView(true, other is not null, me.Pick is not null, other?.Pick is not null,
            me.ListA, me.ListB, me.Pick, IsRevealed ? other!.Pick : null,
            IsRevealed ? other!.Picked : null, me.Revision);
    }

    private Player? Find(string token) =>
        _players.FirstOrDefault(p => p.Key.Matches(token));
}
