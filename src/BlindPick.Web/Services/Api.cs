using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BlindPick.Contracts;

namespace BlindPick.Web.Services;

public sealed class Api(HttpClient http)
{
    public Task<Guid> CreateGameAsync() => OrOfflineAsync(async () =>
    {
        var response = await http.PostAsync("api/games", null);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<GameCreatedDto>())!.Id;
    });

    /// <summary>Takes this browser's anonymous seats into the account first. Null when the sign-in is over.</summary>
    public Task<IReadOnlyList<SavedPickDto>?> MyPicksAsync(Dictionary<Guid, string> seats) => OrOfflineAsync(async () =>
    {
        var response = await http.PostAsJsonAsync("api/me/picks", new DeviceSeatsDto(seats));
        if (response.StatusCode == HttpStatusCode.Unauthorized) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<IReadOnlyList<SavedPickDto>>();
    });

    /// <summary>Claims a seat or recognises the player. Error is set when the game is full or missing.</summary>
    public Task<GameResult> JoinAsync(Guid id, string token) => SendAsync(HttpMethod.Post, $"api/games/{id}/join", token);

    public Task<GameResult> GetGameAsync(Guid id, string token) => SendAsync(HttpMethod.Get, $"api/games/{id}", token);

    public Task<GameResult> SaveAsync(Guid id, string token, string listA, string listB, int pick) =>
        SendAsync(HttpMethod.Put, $"api/games/{id}/lists", token, JsonContent.Create(new SaveListsDto(listA, listB, pick)));

    private Task<GameResult> SendAsync(HttpMethod method, string url, string token, HttpContent? content = null) =>
        OrOfflineAsync(async () =>
    {
        using var request = new HttpRequestMessage(method, url) { Content = content };
        request.Headers.Add("X-Player-Token", token);
        var response = await http.SendAsync(request);
        if (response.StatusCode == HttpStatusCode.NotFound) return new GameResult(null, "This game does not exist.");
        if (response.StatusCode == HttpStatusCode.BadRequest)
            return new GameResult(null, (await response.Content.ReadFromJsonAsync<ErrorDto>())?.Message);
        response.EnsureSuccessStatusCode();
        return new GameResult(await response.Content.ReadFromJsonAsync<GameDto>(), null);
    });

    /// <summary>A timeout or a foreign answer (a Wi-Fi login page) is the same as no connection.</summary>
    private static async Task<T> OrOfflineAsync<T>(Func<Task<T>> request)
    {
        try { return await request(); }
        catch (Exception e) when (e is OperationCanceledException or JsonException or NotSupportedException)
        {
            throw new HttpRequestException("No usable answer from the server.", e);
        }
    }
}

public sealed record GameResult(GameDto? Game, string? Error);
