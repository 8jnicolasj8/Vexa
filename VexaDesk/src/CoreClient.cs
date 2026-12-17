using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace VexaDesk;

/// <summary>
/// Connection to the Core at ws://127.0.0.1:47802/desk with the desktop token.
/// Reconnects with growing delay; exposes a simple event and Send(t, d, id).
/// </summary>
public sealed class CoreClient : IDisposable
{
    private readonly string _token;
    private ClientWebSocket? _socket;
    private readonly SemaphoreSlim _sendGate = new(1, 1);
    private readonly CancellationTokenSource _stop = new();
    private Task? _loop;

    public CoreClient(string? token)
    {
        _token = token ?? Environment.GetEnvironmentVariable("VEXA_DESK_TOKEN") ?? "";
    }

    public bool Connected { get; private set; }
    public event Action<bool>? ConnectionChanged;
    public event Action<string, JsonElement>? Message;
    public event Action<string, JsonElement>? Ack;

    public void Start()
    {
        if (_loop is null) _loop = Task.Run(() => RunAsync(_stop.Token));
    }

    private async Task RunAsync(CancellationToken token)
    {
        var delay = 1000;
        while (!token.IsCancellationRequested)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_token)) { await Task.Delay(5000, token); continue; }
                using var socket = new ClientWebSocket();
                socket.Options.SetRequestHeader("Authorization", $"Bearer {_token}");
                await socket.ConnectAsync(new Uri("ws://127.0.0.1:47802/desk"), token);
                _socket = socket;
                SetConnected(true);
                delay = 1000;
                await ReceiveLoopAsync(socket, token);
            }
            catch (OperationCanceledException) { break; }
            catch { }
            finally
            {
                _socket = null;
                SetConnected(false);
            }
            try { await Task.Delay(delay, token); } catch { break; }
            delay = Math.Min(delay * 2, 15000);
        }
    }

    private async Task ReceiveLoopAsync(ClientWebSocket socket, CancellationToken token)
    {
        var buffer = new byte[64 * 1024];
        while (socket.State == WebSocketState.Open && !token.IsCancellationRequested)
        {
            using var message = new MemoryStream();
            WebSocketReceiveResult result;
            do
            {
                result = await socket.ReceiveAsync(buffer, token);
                if (result.MessageType == WebSocketMessageType.Close) return;
                message.Write(buffer, 0, result.Count);
                if (message.Length > 1024 * 1024) return;
            } while (!result.EndOfMessage);
            try
            {
                using var doc = JsonDocument.Parse(message.ToArray());
                var root = doc.RootElement.Clone();
                if (!root.TryGetProperty("t", out var typeEl)) continue;
                var type = typeEl.GetString() ?? "";
                var data = root.TryGetProperty("d", out var d) ? d.Clone() : default;
                if (type == "ack") Ack?.Invoke(type, data);
                else Message?.Invoke(type, data);
            }
            catch (JsonException) { }
        }
    }

    private void SetConnected(bool value)
    {
        if (Connected == value) return;
        Connected = value;
        ConnectionChanged?.Invoke(value);
    }

    public async Task SendAsync(string type, object? data, string? id = null)
    {
        var socket = _socket;
        if (socket is null || socket.State != WebSocketState.Open) return;
        var json = JsonSerializer.Serialize(new { v = 1, t = type, id, d = data }, Json.Options);
        await _sendGate.WaitAsync();
        try
        {
            await socket.SendAsync(Encoding.UTF8.GetBytes(json), WebSocketMessageType.Text, true, _stop.Token);
        }
        catch { }
        finally { _sendGate.Release(); }
    }

    private async Task<JsonElement?> GetAsync(string path)
    {
        if (string.IsNullOrWhiteSpace(_token)) return null;
        try
        {
            using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(2) };
            using var request = new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Get, "http://127.0.0.1:47802" + path);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _token);
            using var response = await http.SendAsync(request);
            if (!response.IsSuccessStatusCode) return null;
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return doc.RootElement.Clone();
        }
        catch { return null; }
    }

    public async Task<List<DeskWindow>> GetWindowsAsync()
    {
        var root = await GetAsync("/api/desk/windows");
        if (root is null || !root.Value.TryGetProperty("windows", out var array)) return [];
        return array.Deserialize<List<DeskWindow>>(Json.Options) ?? [];
    }

    public async Task<List<AppEntry>> GetAppsAsync()
    {
        var root = await GetAsync("/api/desk/apps");
        if (root is null || !root.Value.TryGetProperty("apps", out var array)) return [];
        return array.Deserialize<List<AppEntry>>(Json.Options) ?? [];
    }

    public void Dispose()
    {
        _stop.Cancel();
        try { _socket?.Abort(); } catch { }
        _sendGate.Dispose();
        _stop.Dispose();
    }
}

public sealed class DeskWindow
{
    public long Hwnd { get; set; }
    public string Title { get; set; } = "";
    public string Process { get; set; } = "";
    public bool IsForeground { get; set; }
}

public static class Json
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };
}
