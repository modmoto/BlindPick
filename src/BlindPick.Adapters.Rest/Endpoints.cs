using BlindPick.Application.UseCases;
using BlindPick.Contracts;
using BlindPick.Domain.Games;

namespace BlindPick.Adapters.Rest;

internal static class Endpoints
{
    public static void MapApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");

        api.MapPost("/games", async (CreateGame create, CancellationToken ct) =>
            new GameCreatedDto(await create.ExecuteAsync(ct)));

        api.MapPost("/games/{id:guid}/join", async (Guid id, HttpRequest request, JoinGame join, CancellationToken ct) =>
            ToDto(await join.ExecuteAsync(id, Token(request), ct)));

        api.MapGet("/games/{id:guid}", async (Guid id, HttpRequest request, GetGame get, CancellationToken ct) =>
            await get.ExecuteAsync(id, Token(request), ct) is { } view ? Results.Ok(ToDto(view)) : Results.NotFound());

        api.MapPost("/games/{id:guid}/choose", async (Guid id, ChooseListDto body, HttpRequest request, ChooseList choose,
                CancellationToken ct) =>
            ToDto(await choose.ExecuteAsync(id, Token(request), body.List, ct)));

        api.MapPost("/games/{id:guid}/withdraw", async (Guid id, HttpRequest request, WithdrawPick withdraw,
                CancellationToken ct) =>
            ToDto(await withdraw.ExecuteAsync(id, Token(request), ct)));
    }

    private static string? Token(HttpRequest request) => request.Headers["X-Player-Token"].FirstOrDefault();

    private static GameDto ToDto(PlayerView v) =>
        new(v.IsPlayer, v.OpponentJoined, v.HasChosen, v.OpponentHasChosen, v.MyList, v.OpponentList);
}
