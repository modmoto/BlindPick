namespace BlindPick.Contracts;

public sealed record GameCreatedDto(Guid Id);

public sealed record GameDto(bool IsPlayer, bool OpponentJoined, bool HasChosen, bool OpponentHasChosen,
    string ListA, string ListB, int Pick, string? MyList, int OpponentPick,
    string? OpponentList);

/// <summary>Pick: 0 none, 1 list A, 2 list B.</summary>
public sealed record SaveListsDto(string? ListA, string? ListB, int Pick);

public sealed record ErrorDto(string Message);

public sealed record AuthConfigDto(string Authority, string ClientId, IReadOnlyList<string> Scopes);

/// <summary>The player keys this browser holds, by game.</summary>
public sealed record DeviceSeatsDto(Dictionary<Guid, string> Tokens);

public sealed record SavedPickDto(Guid Id, DateTimeOffset CreatedAt, GameDto Game);
