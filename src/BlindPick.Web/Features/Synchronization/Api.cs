using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BlindPick.Contracts;

namespace BlindPick.Web.Features.Synchronization;

public sealed class Api(HttpClient http)
{
    public Task<Guid> CreateGameAsync() => OrOfflineAsync(async () =>
    {
        using var response = await http.PostAsync("api/games", null);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<GameCreatedDto>() ?? throw new JsonException()).Id;
    });

    /// <summary>Claims a seat or recognises the player. Error is set when the game is full or missing.</summary>
    public Task<GameResult> JoinAsync(Guid id, string token) => SendAsync(HttpMethod.Post, $"api/games/{id}/join", token);

    public Task<GameResult> GetGameAsync(Guid id, string token, CancellationToken ct) =>
        SendAsync(HttpMethod.Get, $"api/games/{id}", token, ct: ct);

    public Task<GameResult> SaveAsync(Guid id, string token, string listA, string listB, int pick, long revision) =>
        SendAsync(HttpMethod.Put, $"api/games/{id}/lists", token, JsonContent.Create(new SubmitDraftDto(listA, listB, pick, revision)));

    private Task<GameResult> SendAsync(HttpMethod method, string url, string token, HttpContent? content = null, CancellationToken ct = default) =>
        OrOfflineAsync(async () =>
    {
        using var request = new HttpRequestMessage(method, url) { Content = content };
        request.Headers.Add("X-Player-Token", token);
        using var response = await http.SendAsync(request, ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return new GameResult(null, "This game does not exist.", Missing: true);
        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
            return new GameResult(null, (await response.Content.ReadFromJsonAsync<ErrorDto>(ct))?.Message ?? throw new JsonException());
        response.EnsureSuccessStatusCode();
        return new GameResult(await response.Content.ReadFromJsonAsync<GameDto>(ct) ?? throw new JsonException(), null);
    }, ct);

    /// <summary>A timeout or a foreign answer (a Wi-Fi login page) is the same as no connection.</summary>
    private static async Task<T> OrOfflineAsync<T>(Func<Task<T>> request, CancellationToken ct = default)
    {
        try { return await request(); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception e) when (e is OperationCanceledException or JsonException or NotSupportedException)
        {
            throw new HttpRequestException("No usable answer from the server.", e);
        }
    }
}

public sealed record GameResult(GameDto? Game, string? Error, bool Missing = false);
