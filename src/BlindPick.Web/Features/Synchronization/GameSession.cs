using System.Security.Cryptography;
using System.Text.Json;
using BlindPick.Contracts;
using Microsoft.JSInterop;

namespace BlindPick.Web.Features.Synchronization;

public sealed class GameSession(Guid id, Api api, IJSInProcessRuntime js) : IDisposable
{
    private readonly CancellationTokenSource _stop = new();
    private readonly SemaphoreSlim _wake = new(0, 1);
    private readonly DraftSync _sync = new();
    private string _token = "";
    private long _sendAt;
    private bool _refresh;
    private CancellationTokenSource? _poll;
    private string? _stored;
    private string DraftKey => $"blindpick.draft.{id}";

    public GameDto? Game => _sync.Game;
    public Draft? Local => _sync.Pending?.Latest;
    public bool Conflict => _sync.Conflict;
    public bool Offline { get; private set; }
    public bool Sending { get; private set; }
    public bool StorageFailed { get; private set; }
    public string? Error { get; private set; }
    public string? Message { get; private set; }
    public event Action? Changed;

    public void Edit(Draft draft, bool typing)
    {
        _sync.Edit(draft);
        if (typing) Write("blindpick.lists", JsonSerializer.Serialize(draft));
        Persist();
        Message = null;
        _sendAt = Environment.TickCount64 + (typing && Game?.HasChosen == false && !Sending ? 1500 : 0);
        Wake();
    }

    public void Flush()
    {
        _sendAt = 0;
        Wake();
    }

    public void Resolve(bool keepLocal)
    {
        _sync.Resolve(keepLocal);
        Persist();
        Message = null;
        Flush();
        Changed?.Invoke();
    }

    private void Wake()
    {
        if (Ready && !_refresh) _poll?.Cancel();
        if (_wake.CurrentCount == 0) _wake.Release();
    }

    public async Task RunAsync()
    {
        var ct = _stop.Token;
        var key = $"blindpick.token.{id}";
        _token = Read(key) ?? "";
        if (_token.Length == 0)
        {
            _token = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
            Write(key, _token);
        }

        var delay = 2000;
        try
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    if (Game is null) await JoinAsync(ct);
                    else if (_refresh || !Ready)
                    {
                        if (_refresh || !js.Invoke<bool>("app.isHidden")) await PollAsync(ct);
                    }
                    else await SendAsync(ct);
                    Offline = false;
                    delay = 2000;
                }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                {
                    continue;
                }
                catch (HttpRequestException)
                {
                    Offline = true;
                    _refresh = true;
                    delay = Math.Min(8000, delay * 2);
                }

                ct.ThrowIfCancellationRequested();
                Changed?.Invoke();
                if (Error is not null || Game?.OpponentList is not null) return;
                if (Offline) await Task.Delay(delay, ct);
                else if (!_refresh) await WaitForWorkAsync(ct);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
    }

    private async Task WaitForWorkAsync(CancellationToken ct)
    {
        var nextPoll = Environment.TickCount64 + 2000;
        while (!Ready)
        {
            var next = CanSend ? Math.Min(_sendAt, nextPoll) : nextPoll;
            var remaining = next - Environment.TickCount64;
            if (remaining <= 0 || !await _wake.WaitAsync((int)remaining, ct)) return;
        }
    }

    private bool CanSend => Local is not null && !Conflict && Message is null;
    private bool Ready => CanSend && Environment.TickCount64 >= _sendAt;

    private async Task JoinAsync(CancellationToken ct)
    {
        var result = await api.JoinAsync(id, _token);
        ct.ThrowIfCancellationRequested();
        if (result.Game is not { } game) { Error = result.Error; return; }
        _stored = Read(DraftKey);
        var pending = Parse<PendingDraft>(_stored);
        if (pending?.Latest is null && Parse<Draft>(_stored) is { ListA: not null, ListB: not null } legacy)
            pending = new(legacy, -1);
        _sync.Start(game, pending?.Latest is null ? null : pending);
        if (Local is null && game.Revision == 0 && !game.HasChosen && game.ListA == "" && game.ListB == "" &&
            Parse<Draft>(Read("blindpick.lists")) is { ListA: not null, ListB: not null } lists)
            _sync.Edit(lists with { Pick = 0 });
        _refresh = false;
        Persist();
    }

    private async Task PollAsync(CancellationToken ct)
    {
        using var poll = CancellationTokenSource.CreateLinkedTokenSource(ct);
        _poll = poll;
        GameResult result;
        try { result = await api.GetGameAsync(id, _token, poll.Token); }
        finally { _poll = null; }
        ct.ThrowIfCancellationRequested();
        if (result.Game is not { } game) { Error = result.Error; return; }
        _sync.Observe(game);
        _refresh = false;
        Persist();
    }

    private async Task SendAsync(CancellationToken ct)
    {
        var request = _sync.Begin();
        Persist();
        Sending = true;
        Changed?.Invoke();
        try
        {
            var draft = request.Latest;
            var result = await api.SaveAsync(id, _token, draft.ListA, draft.ListB, draft.Pick, request.Revision);
            ct.ThrowIfCancellationRequested();
            if (result.Missing) Error = result.Error;
            else if (result.Game is { } game) _sync.Observe(game);
            else
            {
                if (Local == draft) Message = result.Error;
                _refresh = true;
            }
            Persist();
        }
        finally { Sending = false; }
    }

    private void Persist()
    {
        var value = _sync.Pending is null ? "" : JsonSerializer.Serialize(_sync.Pending);
        if (value == (_stored ?? "")) return;
        var current = Read(DraftKey);
        if (!string.IsNullOrEmpty(current) && current != _stored) { StorageFailed = true; return; }
        Write(DraftKey, value);
        _stored = value;
    }

    private static T? Parse<T>(string? value)
    {
        try { return string.IsNullOrEmpty(value) ? default : JsonSerializer.Deserialize<T>(value); }
        catch (JsonException) { return default; }
    }

    private string? Read(string key)
    {
        try { return js.Invoke<string?>("localStorage.getItem", key); }
        catch (JSException) { StorageFailed = true; return null; }
    }

    private void Write(string key, string value)
    {
        try { js.InvokeVoid("localStorage.setItem", key, value); }
        catch (JSException) { StorageFailed = true; }
    }

    public void Dispose() => _stop.Cancel();
}
