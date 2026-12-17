using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace VexaDeck.Server.Services;

internal sealed record CalendarStatus(string State, bool Connected, string ClientId, string? Message, string? LastSync);
internal sealed record CalendarEventInfo(string Id, string Title, DateTimeOffset Start, DateTimeOffset End, string? Location);
internal sealed record CalendarAddRequest(string Title, string Start, int DurationMin = 60);

/// <summary>
/// Google Calendar for VexaDesk: OAuth 2.0 + PKCE with loopback redirect,
/// tokens protected with DPAPI, automatic refresh and a clear "reauth" state.
/// The client ID is the user's own (config.desk.calendar.clientId).
/// </summary>
internal sealed class CalendarService : IDisposable
{
    public const int LoopbackPort = 47803;
    public const string RedirectUri = "http://127.0.0.1:47803/callback";
    private const string Scope = "https://www.googleapis.com/auth/calendar.events";
    private const int TokenEndpoint = 0;

    private sealed record StoredTokens(string AccessToken, string RefreshToken, DateTimeOffset ExpiresAt);

    private readonly string _dataDir;
    private readonly string _tokenPath;
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(20) };
    private readonly SemaphoreSlim _gate = new(1, 1);
    private StoredTokens? _tokens;
    private string? _lastSync;
    private bool _reauth;
    private string? _error;

    public CalendarService(string dataDir)
    {
        _dataDir = dataDir;
        _tokenPath = Path.Combine(dataDir, "calendar.tokens");
        Load();
    }

    /// <summary>Raised with the serialized <c>calendar.state</c> payload.</summary>
    public event Action<string>? StateChanged;

    public bool HasTokens => _tokens is not null;

    public CalendarStatus GetStatus(string clientId)
    {
        var state = string.IsNullOrWhiteSpace(clientId) ? "no_client"
            : _reauth ? "reauth"
            : _tokens is not null ? "connected"
            : "disconnected";
        var message = state switch
        {
            "no_client" => "Falta el Client ID de Google.",
            "reauth" => "La sesión de Google venció. Reconectar.",
            _ => _error
        };
        return new CalendarStatus(state, state == "connected", clientId ?? "", message, _lastSync);
    }

    public object BuildStatePayload(string clientId, IReadOnlyList<CalendarEventInfo>? events = null)
    {
        var status = GetStatus(clientId);
        return new
        {
            state = status.State,
            connected = status.Connected,
            message = status.Message,
            lastSync = status.LastSync,
            events = events ?? []
        };
    }

    public void Disconnect()
    {
        _tokens = null;
        _reauth = false;
        _error = null;
        try { if (File.Exists(_tokenPath)) File.Delete(_tokenPath); } catch { }
        Notify();
    }

    public async Task<CalendarStatus> ConnectAsync(string clientId, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(clientId)) throw new InvalidOperationException("Falta el Client ID de Google.");
        clientId = clientId.Trim();

        var verifier = Base64Url(RandomNumberGenerator.GetBytes(48));
        var challenge = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var state = Base64Url(RandomNumberGenerator.GetBytes(16));

        using var listener = new HttpListener();
        listener.Prefixes.Add($"http://127.0.0.1:{LoopbackPort}/");
        listener.Start();

        var authUrl = "https://accounts.google.com/o/oauth2/v2/auth?" + string.Join("&", new Dictionary<string, string>
        {
            ["client_id"] = clientId,
            ["redirect_uri"] = RedirectUri,
            ["response_type"] = "code",
            ["scope"] = Scope,
            ["access_type"] = "offline",
            ["prompt"] = "consent",
            ["state"] = state,
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = "S256"
        }.Select(pair => $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));

        try { Process.Start(new ProcessStartInfo(authUrl) { UseShellExecute = true }); }
        catch { listener.Stop(); throw new InvalidOperationException("No se pudo abrir el navegador para conectar Google."); }

        string? code = null;
        string? receivedState = null;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromMinutes(3));
        try
        {
            var contextTask = listener.GetContextAsync();
            var completed = await Task.WhenAny(contextTask, Task.Delay(Timeout.Infinite, timeout.Token));
            if (completed != contextTask) throw new OperationCanceledException("La conexión con Google se canceló o venció.");
            var context = await contextTask;
            code = context.Request.QueryString["code"];
            receivedState = context.Request.QueryString["state"];
            _error = context.Request.QueryString["error"];
            var html = code is not null
                ? "<html><body style='background:#0B0C0F;color:#EEF0F4;font-family:sans-serif;text-align:center;padding:60px'><h2>Vexa</h2><p>Listo. Ya podés cerrar esta pestaña y volver a Studio.</p></body></html>"
                : "<html><body style='background:#0B0C0F;color:#EEF0F4;font-family:sans-serif;text-align:center;padding:60px'><h2>Vexa</h2><p>No se pudo conectar. Volvé a Studio e intentá de nuevo.</p></body></html>";
            var bytes = Encoding.UTF8.GetBytes(html);
            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.ContentLength64 = bytes.Length;
            await context.Response.OutputStream.WriteAsync(bytes, token);
            context.Response.Close();
        }
        finally { listener.Stop(); }

        if (string.IsNullOrEmpty(code) || receivedState != state)
        {
            _error = string.IsNullOrEmpty(_error) ? "Google no devolvió un código válido." : _error;
            Notify();
            throw new InvalidOperationException($"No se pudo conectar con Google: {_error}");
        }

        var tokens = await ExchangeAsync(new Dictionary<string, string>
        {
            ["client_id"] = clientId,
            ["code"] = code,
            ["code_verifier"] = verifier,
            ["grant_type"] = "authorization_code",
            ["redirect_uri"] = RedirectUri
        }, token);
        if (tokens is null) throw new InvalidOperationException("Google rechazó el código de autorización.");
        _tokens = tokens;
        _reauth = false;
        _error = null;
        Save();
        Notify();
        return GetStatus(clientId);
    }

    private async Task<StoredTokens?> ExchangeAsync(Dictionary<string, string> form, CancellationToken token)
    {
        using var content = new FormUrlEncodedContent(form);
        using var response = await _http.PostAsync("https://oauth2.googleapis.com/token", content, token);
        var body = await response.Content.ReadAsStringAsync(token);
        if (!response.IsSuccessStatusCode)
        {
            _error = body.Length > 300 ? body[..300] : body;
            if (body.Contains("invalid_grant", StringComparison.OrdinalIgnoreCase)) _reauth = true;
            return null;
        }
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        var access = root.TryGetProperty("access_token", out var a) ? a.GetString() : null;
        if (string.IsNullOrEmpty(access)) return null;
        var refresh = root.TryGetProperty("refresh_token", out var r) ? r.GetString() : null;
        var expires = root.TryGetProperty("expires_in", out var e) && e.TryGetInt32(out var secs) ? secs : 3600;
        return new StoredTokens(access, refresh ?? _tokens?.RefreshToken ?? "", DateTimeOffset.UtcNow.AddSeconds(Math.Max(30, expires - 60)));
    }

    private async Task<string?> EnsureAccessTokenAsync(string clientId, CancellationToken token)
    {
        await _gate.WaitAsync(token);
        try
        {
            if (_tokens is null) return null;
            if (_tokens.ExpiresAt > DateTimeOffset.UtcNow) return _tokens.AccessToken;
            if (string.IsNullOrWhiteSpace(_tokens.RefreshToken) || string.IsNullOrWhiteSpace(clientId))
            {
                _reauth = true;
                return null;
            }
            var refreshed = await ExchangeAsync(new Dictionary<string, string>
            {
                ["client_id"] = clientId.Trim(),
                ["refresh_token"] = _tokens.RefreshToken,
                ["grant_type"] = "refresh_token"
            }, token);
            if (refreshed is null)
            {
                _reauth = true;
                Save();
                Notify();
                return null;
            }
            _tokens = refreshed;
            _reauth = false;
            Save();
            return _tokens.AccessToken;
        }
        finally { _gate.Release(); }
    }

    public async Task<IReadOnlyList<CalendarEventInfo>> ListEventsAsync(string clientId, CancellationToken token)
    {
        var access = await EnsureAccessTokenAsync(clientId, token);
        if (access is null) return [];
        var timeMin = Uri.EscapeDataString(DateTimeOffset.UtcNow.AddMinutes(-5).ToString("o"));
        var url = $"https://www.googleapis.com/calendar/v3/calendars/primary/events?timeMin={timeMin}&singleEvents=true&orderBy=startTime&maxResults=5";
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", access);
        using var response = await _http.SendAsync(request, token);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            _reauth = true;
            Notify();
            return [];
        }
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(token);
        var events = ParseEvents(json);
        _lastSync = DateTimeOffset.UtcNow.ToString("o");
        return events;
    }

    public static IReadOnlyList<CalendarEventInfo> ParseEvents(string json)
    {
        var list = new List<CalendarEventInfo>();
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("items", out var items)) return list;
        foreach (var item in items.EnumerateArray())
        {
            var id = item.TryGetProperty("id", out var idEl) ? idEl.GetString() ?? "" : "";
            var title = item.TryGetProperty("summary", out var sum) ? sum.GetString() ?? "(sin título)" : "(sin título)";
            var location = item.TryGetProperty("location", out var loc) ? loc.GetString() : null;
            if (!TryReadDate(item, "start", out var start)) continue;
            if (!TryReadDate(item, "end", out var end)) end = start.AddHours(1);
            list.Add(new CalendarEventInfo(id, title, start, end, location));
        }
        return list;
    }

    private static bool TryReadDate(JsonElement item, string property, out DateTimeOffset value)
    {
        value = default;
        if (!item.TryGetProperty(property, out var node)) return false;
        if (node.TryGetProperty("dateTime", out var dt) && dt.TryGetDateTimeOffset(out value)) return true;
        if (node.TryGetProperty("date", out var d) && DateTimeOffset.TryParse(d.GetString() + "T00:00:00Z", out value)) return true;
        return false;
    }

    public async Task<CalendarEventInfo> AddEventAsync(string clientId, CalendarAddRequest request, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(request.Title)) throw new InvalidOperationException("Falta el título del evento.");
        if (!DateTimeOffset.TryParse(request.Start, out var start))
            throw new InvalidOperationException("La fecha y hora del evento no es válida.");
        var access = await EnsureAccessTokenAsync(clientId, token)
            ?? throw new InvalidOperationException(_reauth ? "La sesión de Google venció. Reconectar." : "Google Calendar no está conectado.");
        var duration = Math.Clamp(request.DurationMin, 5, 1440);
        var end = start.AddMinutes(duration);
        var payload = JsonSerializer.Serialize(new
        {
            summary = request.Title.Trim(),
            start = new { dateTime = start.ToString("o") },
            end = new { dateTime = end.ToString("o") }
        });
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "https://www.googleapis.com/calendar/v3/calendars/primary/events");
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", access);
        httpRequest.Content = new StringContent(payload, Encoding.UTF8, "application/json");
        using var response = await _http.SendAsync(httpRequest, token);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            _reauth = true;
            Notify();
            throw new InvalidOperationException("La sesión de Google venció. Reconectar.");
        }
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(token);
            throw new InvalidOperationException($"Google Calendar rechazó el evento: {(body.Length > 200 ? body[..200] : body)}");
        }
        var json = await response.Content.ReadAsStringAsync(token);
        var list = ParseEvents($"{{\"items\":[{json}]}}");
        return list.FirstOrDefault() ?? new CalendarEventInfo("", request.Title, start, end, null);
    }

    public void MarkReauth()
    {
        _reauth = true;
        Notify();
    }

    private void Notify() => StateChanged?.Invoke("changed");

    private void Load()
    {
        try
        {
            if (!File.Exists(_tokenPath)) return;
            var plain = Dpapi.Unprotect(File.ReadAllText(_tokenPath).Trim());
            if (plain is null) return;
            _tokens = JsonSerializer.Deserialize<StoredTokens>(plain);
        }
        catch { _tokens = null; }
    }

    private void Save()
    {
        try
        {
            if (_tokens is null) return;
            var protectedValue = Dpapi.Protect(JsonSerializer.Serialize(_tokens));
            if (protectedValue is not null) File.WriteAllText(_tokenPath, protectedValue);
        }
        catch { }
    }

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public void Dispose()
    {
        _http.Dispose();
        _gate.Dispose();
    }
}
