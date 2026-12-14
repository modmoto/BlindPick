using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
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
            ["openid", "profile", "email", "roles", auth.Audience, "offline_access"])); // a refresh token

        api.MapPost("/games", async (CreateGame create, CancellationToken ct) =>
            new GameCreatedDto(await create.ExecuteAsync(ct)));

        api.MapPost("/games/{id:guid}/join", async (Guid id, HttpRequest request, JoinGame join, CancellationToken ct) =>
            ToDto(await join.ExecuteAsync(id, Token(request), ct)));

        api.MapGet("/games/{id:guid}", async (Guid id, HttpRequest request, GetGame get, CancellationToken ct) =>
            await get.ExecuteAsync(id, Token(request), ct) is { } view ? Results.Ok(ToDto(view)) : Results.NotFound());

        api.MapPost("/games/{id:guid}/choose", async (Guid id, ChooseListDto body, HttpRequest request, ChooseList choose,
                CancellationToken ct) =>
            ToDto(await choose.ExecuteAsync(id, Token(request), body.List, ct)));

        api.MapGet("/me", (ClaimsPrincipal user) => new MeDto(user.Identity?.Name, user.IsInRole(Roles.Admin)))
            .RequireAuthorization();

        // signing out also closes the dashboard in this browser; needs no sign-in, it only takes away
        api.MapDelete("/dashboard-session", async (HttpContext context) =>
        {
            await context.SignOutAsync(Auth.Dashboard);
            return Results.NoContent();
        });

        MapAdmin(api.MapGroup("/admin").RequireAuthorization(Auth.Admin));
    }

    private static void MapAdmin(RouteGroupBuilder admin)
    {
        admin.MapPost("/sync", (RequestCleanup request) =>
        {
            request.Execute();
            return Results.Accepted();
        });

        // lets this browser open /hangfire for a while
        admin.MapPost("/dashboard-session", async (HttpContext context) =>
        {
            await context.SignInAsync(Auth.Dashboard, Auth.ForDashboard(context.User));
            return Results.NoContent();
        });
    }

    private static string? Token(HttpRequest request) => request.Headers["X-Player-Token"].FirstOrDefault();

    private static GameDto ToDto(PlayerView v) =>
        new(v.IsPlayer, v.OpponentJoined, v.HasChosen, v.OpponentHasChosen, v.MyList, v.OpponentList);
}
