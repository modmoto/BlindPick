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

        api.MapGet("/games/{id:guid}", async (Guid id, HttpContext http, GetGame get, CancellationToken ct) =>
            await get.ExecuteAsync(id, Token(http.Request), ct) is { } view
                ? Unchanged.OrOk(http, ToDto(view))
                : Results.NotFound());

        api.MapPut("/games/{id:guid}/lists", async (Guid id, SubmitDraftDto body, HttpRequest request, SubmitDraft submit,
                CancellationToken ct) =>
            body.Revision is not { } revision
                ? Results.Json(new ErrorDto("Reload BlindPick before submitting."), statusCode: 428)
                : Results.Ok(ToDto(await submit.ExecuteAsync(id, Token(request), body.ListA, body.ListB,
                    body.Pick == 0 ? null : (Side)body.Pick, revision, ct))));
    }

    private static string? Token(HttpRequest request) => request.Headers["X-Player-Token"].FirstOrDefault();

    private static GameDto ToDto(PlayerView v) =>
        new(v.IsPlayer, v.OpponentJoined, v.HasChosen, v.OpponentHasChosen, v.ListA, v.ListB, (int?)v.Pick ?? 0, v.MyList,
            (int?)v.OpponentPick ?? 0, v.OpponentList, v.Revision);
}
