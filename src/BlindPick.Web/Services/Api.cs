using System.Net;
using System.Net.Http.Json;
using BlindPick.Contracts;

namespace BlindPick.Web.Services;

public sealed class Api(HttpClient http)
{
    public async Task<Guid> CreateGameAsync()
    {
        var response = await http.PostAsync("api/games", null);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<GameCreatedDto>())!.Id;
    }

    /// <summary>Claims a seat or recognises the player. Error is set when the game is full or missing.</summary>
    public Task<GameResult> JoinAsync(Guid id, string token) => SendAsync(HttpMethod.Post, $"api/games/{id}/join", token);

    public Task<GameResult> GetGameAsync(Guid id, string token) => SendAsync(HttpMethod.Get, $"api/games/{id}", token);

    public Task<GameResult> ChooseAsync(Guid id, string token, string list) =>
        SendAsync(HttpMethod.Post, $"api/games/{id}/choose", token, JsonContent.Create(new ChooseListDto(list)));

    private async Task<GameResult> SendAsync(HttpMethod method, string url, string token, HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, url) { Content = content };
        request.Headers.Add("X-Player-Token", token);
        var response = await http.SendAsync(request);
        if (response.StatusCode == HttpStatusCode.NotFound) return new GameResult(null, "This game does not exist.");
        if (response.StatusCode == HttpStatusCode.BadRequest)
            return new GameResult(null, (await response.Content.ReadFromJsonAsync<ErrorDto>())?.Message);
        response.EnsureSuccessStatusCode();
        return new GameResult(await response.Content.ReadFromJsonAsync<GameDto>(), null);
    }

    public Task<MeDto?> MeAsync() => http.GetFromJsonAsync<MeDto>("api/me");

    public async Task RequestSyncAsync() => (await http.PostAsync("api/admin/sync", null)).EnsureSuccessStatusCode();

    public async Task OpenDashboardSessionAsync() =>
        (await http.PostAsync("api/admin/dashboard-session", null)).EnsureSuccessStatusCode();

    public async Task CloseDashboardSessionAsync() =>
        (await http.DeleteAsync("api/dashboard-session")).EnsureSuccessStatusCode();
}

public sealed record GameResult(GameDto? Game, string? Error);
