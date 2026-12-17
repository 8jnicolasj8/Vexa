using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace VexaDeck.Server.Services;

/// <summary>
/// Fan-out of Core events to the connected VexaDesk windows and the small
/// history of agent events (<c>vexa notify</c>).
/// </summary>
internal sealed class DeskService
{
    private sealed class DeskClient
    {
        public required WebSocket Socket { get; init; }
        public SemaphoreSlim Gate { get; } = new(1, 1);
    }

    private readonly ConcurrentDictionary<Guid, DeskClient> _clients = new();
    private readonly object _historyLock = new();
    private readonly List<DeskAgentEvent> _agentEvents = [];
    private readonly DeskTokenService _tokens;

    public DeskService(DeskTokenService tokens) => _tokens = tokens;

    public int ClientCount => _clients.Count;
    public event Action? ClientsChanged;

    public Guid AddClient(WebSocket socket)
    {
        var id = Guid.NewGuid();
        _clients[id] = new DeskClient { Socket = socket };
        _tokens.RecordConnection();
        ClientsChanged?.Invoke();
        return id;
    }

    public void RemoveClient(Guid id)
    {
        if (_clients.TryRemove(id, out var client))
        {
            try { client.Gate.Dispose(); } catch { }
            ClientsChanged?.Invoke();
        }
    }

    public DeskAgentEvent AddAgentEvent(DeskAgentEvent evt)
    {
        lock (_historyLock)
        {
            _agentEvents.Insert(0, evt);
            if (_agentEvents.Count > 30) _agentEvents.RemoveRange(30, _agentEvents.Count - 30);
        }
        return evt;
    }

    public IReadOnlyList<DeskAgentEvent> RecentAgentEvents()
    {
        lock (_historyLock) return _agentEvents.ToList();
    }

    public void DisconnectAll()
    {
        foreach (var entry in _clients)
        {
            try { entry.Value.Socket.Abort(); } catch { }
        }
    }

    public void Broadcast(string json) => Broadcast(Encoding.UTF8.GetBytes(json));

    public void Broadcast(byte[] payload)
    {
        foreach (var entry in _clients)
        {
            _ = SendAsync(entry.Value, payload, CancellationToken.None);
        }
    }

    /// <summary>Single write path for one client: initial state, acks and broadcasts share the gate.</summary>
    public Task SendTo(Guid id, string json, CancellationToken token) =>
        _clients.TryGetValue(id, out var client)
            ? SendAsync(client, Encoding.UTF8.GetBytes(json), token)
            : Task.CompletedTask;

    public void BroadcastEvent(string type, object data)
    {
        Broadcast(JsonSerializer.Serialize(new { v = 1, t = type, d = data }, ConfigService.JsonOptions));
    }

    private static async Task SendAsync(DeskClient client, byte[] payload, CancellationToken token)
    {
        try
        {
            await client.Gate.WaitAsync(token);
            try
            {
                if (client.Socket.State != WebSocketState.Open) return;
                await client.Socket.SendAsync(payload, WebSocketMessageType.Text, true, token);
            }
            finally { client.Gate.Release(); }
        }
        catch { }
    }
}

internal sealed record DeskAgentEvent(string Tool, string Status, string Title, string Message, bool Estimated, DateTimeOffset At);
