namespace BlindPick.Contracts;

public sealed record GameCreatedDto(Guid Id);

public sealed record GameDto(bool IsPlayer, bool OpponentJoined, bool HasChosen, bool OpponentHasChosen,
    string? MyList, string? OpponentList);

public sealed record ChooseListDto(string? List);

public sealed record ErrorDto(string Message);

public sealed record AuthConfigDto(string Authority, string ClientId, IReadOnlyList<string> Scopes);

public sealed record MeDto(string? Name, bool IsAdmin);
