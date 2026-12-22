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
    string ListA, string ListB, Side? Pick, Side? OpponentPick, string? OpponentList)
{
    public string? MyList => Pick switch { Side.A => ListA.Trim(), Side.B => ListB.Trim(), _ => null };
}

/// <summary>Who is asking: the random key of the browser and, when signed in, the account.</summary>
public sealed record PlayerKey(string? Token, string? UserId = null);

public sealed class Player(string token, string listA = "", string listB = "", Side? pick = null, string? userId = null)
{
    public string Token { get; } = token;

    /// <summary>The account the seat belongs to, null for an anonymous seat.</summary>
    public string? UserId { get; internal set; } = userId;
    public string ListA { get; internal set; } = listA;
    public string ListB { get; internal set; } = listB;
    public Side? Pick { get; internal set; } = pick;

    /// <summary>The picked list, null without a pick.</summary>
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
    public IReadOnlyList<Player> Players => _players;

    public static Game Create(DateTimeOffset now) => new(Guid.NewGuid(), now, 0, []);

    /// <summary>For the persistence adapter.</summary>
    public static Game Restore(Guid id, DateTimeOffset createdAt, int version, IEnumerable<Player> players) =>
        new(id, createdAt, version, [.. players]);

    /// <summary>Claims a free seat, or recognises a player who already has one.</summary>
    public void Join(PlayerKey key)
    {
        RequireToken(key.Token);
        Claim(key);
        if (Find(key) is not null) return;
        if (_players.Count >= MaxPlayers) throw new DomainException("This game already has two players.");
        _players.Add(new Player(key.Token!, userId: key.UserId));
    }

    /// <summary>
    /// Gives the anonymous seat of this browser to the signed-in account. An account never holds both seats.
    /// Returns whether anything changed.
    /// </summary>
    public bool Claim(PlayerKey key)
    {
        if (key.UserId is null || _players.Any(p => p.UserId == key.UserId)) return false;
        var seat = _players.FirstOrDefault(p => p.UserId is null && SameToken(p.Token, key.Token));
        if (seat is null) return false;
        seat.UserId = key.UserId;
        return true;
    }

    /// <summary>Stores both lists and the pick (null: none). Locked once both players have picked.</summary>
    public void Save(PlayerKey key, string? listA, string? listB, Side? pick)
    {
        RequireToken(key.Token);
        var player = Find(key) ?? throw new DomainException("You are not a player of this game.");
        if (_players.Count == MaxPlayers && _players.All(p => p.Pick is not null))
            throw new DomainException("Both players have chosen, the picks are locked.");
        var a = listA ?? "";
        var b = listB ?? "";
        if (a.Length > MaxListLength || b.Length > MaxListLength)
            throw new DomainException($"A list has at most {MaxListLength} characters.");
        if (pick is { } side && !Enum.IsDefined(side)) throw new DomainException("Unknown list.");
        (player.ListA, player.ListB, player.Pick) = (a, b, pick);
    }

    public PlayerView ViewFor(PlayerKey key)
    {
        var me = Find(key);
        if (me is null) return new PlayerView(false, _players.Count > 0, false, false, "", "", null, null, null);

        var other = _players.FirstOrDefault(p => p != me);
        var revealed = me.Pick is not null && other?.Pick is not null;
        return new PlayerView(true, other is not null, me.Pick is not null, other?.Pick is not null,
            me.ListA, me.ListB, me.Pick, revealed ? other!.Pick : null,
            revealed ? other!.Picked : null);
    }

    /// <summary>
    /// The account's seat, else the one of this browser. A signed-in user never gets the seat of another account
    /// through a shared browser.
    /// </summary>
    private Player? Find(PlayerKey key) =>
        (key.UserId is null ? null : _players.FirstOrDefault(p => p.UserId == key.UserId))
        ?? _players.FirstOrDefault(p => (key.UserId is null || p.UserId is null) && SameToken(p.Token, key.Token));

    private static bool SameToken(string expected, string? actual) =>
        actual is not null && CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(actual));

    private static void RequireToken(string? token)
    {
        if (token is null || token.Length < MinTokenLength) throw new DomainException("Your browser sent no valid player key.");
    }
}
