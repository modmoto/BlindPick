namespace BlindPick.Contracts;

public sealed record GameCreatedDto(Guid Id);

public sealed record GameDto(bool IsPlayer, bool OpponentJoined, bool HasChosen, bool OpponentHasChosen,
    string ListA, string ListB, int Pick, string? MyList, int OpponentPick,
    string? OpponentList, long Revision);

/// <summary>Pick: 0 none, 1 list A, 2 list B.</summary>
public sealed record SubmitDraftDto(string? ListA, string? ListB, int Pick, long? Revision);

public sealed record ErrorDto(string Message);
