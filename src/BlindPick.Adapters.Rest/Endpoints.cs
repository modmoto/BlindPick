using System.Security.Claims;
using BlindPick.Application.UseCases;
using BlindPick.Contracts;
using BlindPick.Domain.Games;

namespace BlindPick.Adapters.Rest;

internal static class Endpoints
{
    public static void MapApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");

        api.MapGet("/auth-config", (AuthOptions auth) => new AuthConfigDto(auth.Authority, auth.ClientId,
            ["openid", "profile", "email", auth.Audience, "offline_access"])); // a refresh token

        api.MapPost("/me/picks", async (DeviceSeatsDto device, ClaimsPrincipal user, ClaimSeats claim, GetMyPicks picks,
                CancellationToken ct) =>
            {
                await claim.ExecuteAsync(UserId(user)!, device.Tokens, ct);
                return (await picks.ExecuteAsync(UserId(user)!, ct))
                    .Select(p => new SavedPickDto(p.Id, p.CreatedAt, ToDto(p.View)));
            })
            .RequireAuthorization();

        api.MapPost("/games", async (CreateGame create, CancellationToken ct) =>
            new GameCreatedDto(await create.ExecuteAsync(ct)));

        api.MapPost("/games/{id:guid}/join", async (Guid id, HttpRequest request, JoinGame join, CancellationToken ct) =>
            ToDto(await join.ExecuteAsync(id, Key(request), ct)));

        api.MapGet("/games/{id:guid}", async (Guid id, HttpContext http, GetGame get, CancellationToken ct) =>
            await get.ExecuteAsync(id, Key(http.Request), ct) is { } view
                ? Unchanged.OrOk(http, ToDto(view))
                : Results.NotFound());

        api.MapPut("/games/{id:guid}/lists", async (Guid id, SaveListsDto body, HttpRequest request, SaveLists save,
                CancellationToken ct) =>
            ToDto(await save.ExecuteAsync(id, Key(request), body.ListA, body.ListB,
                body.Pick == 0 ? null : (Side)body.Pick, ct)));
    }

    private static PlayerKey Key(HttpRequest request) =>
        new(request.Headers["X-Player-Token"].FirstOrDefault(), UserId(request.HttpContext.User));

    private static string? UserId(ClaimsPrincipal user) => user.FindFirst("sub")?.Value;

    private static GameDto ToDto(PlayerView v) =>
        new(v.IsPlayer, v.OpponentJoined, v.HasChosen, v.OpponentHasChosen, v.ListA, v.ListB, (int?)v.Pick ?? 0, v.MyList,
            (int?)v.OpponentPick ?? 0, v.OpponentList);
}
