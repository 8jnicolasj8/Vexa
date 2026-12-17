using System.Text.Json;
using System.Text.Json.Serialization;

namespace VexaDesk;

public sealed class DeskFavorite
{
    public string Path { get; set; } = "";
    public string Aumid { get; set; } = "";
    public string Name { get; set; } = "";
}

public sealed class DeskLauncher
{
    public string Hotkey { get; set; } = "Ctrl+Alt+Space";
    public List<DeskFavorite>? Favorites { get; set; } = [];
}

public sealed class DeskIslandModules
{
    public bool Media { get; set; } = true;
    public bool Agents { get; set; } = true;
    public bool Pomodoro { get; set; } = true;
    public bool Calendar { get; set; }
    public bool Alerts { get; set; } = true;

    public bool Get(string key) => key switch
    {
        "media" => Media, "agents" => Agents, "pomodoro" => Pomodoro, "calendar" => Calendar, "alerts" => Alerts,
        _ => false
    };
}

public sealed class DeskIsland
{
    public DeskIslandModules Modules { get; set; } = new();
    public List<string>? Order { get; set; } = ["media", "agents", "pomodoro", "calendar", "alerts"];
    public bool HideInFullscreen { get; set; } = true;
}

public sealed class DeskPomodoro
{
    public int FocusMin { get; set; } = 25;
    public int BreakMin { get; set; } = 5;
    public int LongBreakMin { get; set; } = 15;
    public int Cycles { get; set; } = 4;
}

public sealed class DeskAgentKnown
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public List<string>? Processes { get; set; } = [];
}

public sealed class DeskAgents
{
    public List<DeskAgentKnown>? Known { get; set; } = [];
    public bool FallbackDetection { get; set; } = true;
    public int IdleSeconds { get; set; } = 20;
}

public sealed class DeskCalendar
{
    public string Provider { get; set; } = "google";
    public string ClientId { get; set; } = "";
    public bool Connected { get; set; }
}

public sealed class DeskTaskbarCentral
{
    public bool Wifi { get; set; } = true;
    public bool Bluetooth { get; set; } = true;
    public bool Mixer { get; set; } = true;
}

public sealed class DeskTaskbar
{
    public bool Enabled { get; set; }
    public bool ShowClock { get; set; } = true;
    public DeskTaskbarCentral Central { get; set; } = new();
    public List<string>? DefaultApps { get; set; } = [];
}

public sealed class DeskConfig
{
    public bool Enabled { get; set; }
    public DeskLauncher Launcher { get; set; } = new();
    public DeskIsland Island { get; set; } = new();
    public DeskPomodoro Pomodoro { get; set; } = new();
    public DeskAgents Agents { get; set; } = new();
    public DeskCalendar Calendar { get; set; } = new();
    public DeskTaskbar Taskbar { get; set; } = new();
}

public sealed class ContextState
{
    public string BoardId { get; set; } = "";
    public string ModeId { get; set; } = "";
    public string Process { get; set; } = "";
    public string Reason { get; set; } = "auto";
    public bool Pinned { get; set; }
    public string Accent { get; set; } = "#FF7A3D";
    public string BoardName { get; set; } = "";
    public string ModeName { get; set; } = "";
    public List<string> TaskbarApps { get; set; } = [];
    public DeskConfig? Desk { get; set; }
}

public sealed class MediaInfo
{
    public string Title { get; set; } = "";
    public string Artist { get; set; } = "";
    public string Album { get; set; } = "";
    public bool IsPlaying { get; set; }
    public string? ArtUrl { get; set; }
    public string App { get; set; } = "";
    public double Position { get; set; }
    public double Duration { get; set; }
}

public sealed class AlertInfo
{
    public string AlertId { get; set; } = "";
    public string Severity { get; set; } = "info";
    public string? Metric { get; set; }
    public string Text { get; set; } = "";
    public double? Value { get; set; }
    public bool Banner { get; set; } = true;
}

public sealed class AgentEventInfo
{
    public string Tool { get; set; } = "";
    public string Status { get; set; } = "info";
    public string Title { get; set; } = "";
    public string Message { get; set; } = "";
    public bool Estimated { get; set; }
    public DateTimeOffset At { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class CalendarEventInfo
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public DateTimeOffset Start { get; set; }
    public DateTimeOffset End { get; set; }
    public string? Location { get; set; }
}

public sealed class AudioSessionInfo
{
    public string Process { get; set; } = "";
    public string Name { get; set; } = "";
    public int Volume { get; set; }
    public bool Muted { get; set; }
    public bool Active { get; set; }
}

public sealed class CalendarState
{
    public string State { get; set; } = "disconnected";
    public bool Connected { get; set; }
    public string? Message { get; set; }
    public List<CalendarEventInfo> Events { get; set; } = [];
}

public sealed class AppEntry
{
    public string Name { get; set; } = "";
    public string Launch { get; set; } = "";
    public string? Aumid { get; set; }
    public string Source { get; set; } = "";
    public bool IsUwp => !string.IsNullOrEmpty(Aumid) && Source == "apps";
    public string Key => string.IsNullOrEmpty(Aumid) ? Launch : Aumid!;
}

public sealed class DeskState
{
    public DeskConfig Desk { get; set; } = new();
    public ContextState Context { get; set; } = new();
    public MediaInfo Media { get; set; } = new();
    public CalendarState Calendar { get; set; } = new();
    public List<AgentEventInfo> AgentEvents { get; } = [];
    public List<AppEntry> Apps { get; set; } = [];
    public List<AudioSessionInfo> AudioSessions { get; set; } = [];
    public double MasterVolume { get; set; } = 50;
    public bool CoreConnected { get; set; }

    public event Action? DeskChanged;
    public event Action? ContextChanged;
    public event Action? MediaChanged;
    public event Action? CalendarChanged;
    public event Action? ConnectedChanged;
    public event Action<AgentEventInfo>? AgentEvent;
    public event Action<AlertInfo>? Alert;

    public void ApplyConfig(JsonElement data)
    {
        if (data.ValueKind == JsonValueKind.Object && data.TryGetProperty("config", out var config))
        {
            if (config.TryGetProperty("desk", out var desk) && desk.ValueKind == JsonValueKind.Object)
            {
                Desk = desk.Deserialize<DeskConfig>(Json.Options) ?? new DeskConfig();
                DeskChanged?.Invoke();
            }
        }
    }

    public void ApplyContext(JsonElement data)
    {
        var next = data.Deserialize<ContextState>(Json.Options);
        if (next is null) return;
        Context = next;
        if (next.Desk is not null)
        {
            Desk = next.Desk;
            DeskChanged?.Invoke();
        }
        ContextChanged?.Invoke();
    }

    public void ApplyMedia(JsonElement data)
    {
        var next = data.Deserialize<MediaInfo>(Json.Options);
        if (next is null) return;
        Media = next;
        MediaChanged?.Invoke();
    }

    public void ApplyCalendar(JsonElement data)
    {
        var next = data.Deserialize<CalendarState>(Json.Options);
        if (next is null) return;
        Calendar = next;
        CalendarChanged?.Invoke();
    }

    public void AddAgentEvent(JsonElement data)
    {
        var next = data.Deserialize<AgentEventInfo>(Json.Options);
        if (next is null) return;
        AgentEvents.Insert(0, next);
        if (AgentEvents.Count > 12) AgentEvents.RemoveRange(12, AgentEvents.Count - 12);
        AgentEvent?.Invoke(next);
    }

    public void HandleMessage(string type, JsonElement data)
    {
        switch (type)
        {
            case "welcome":
            case "config.updated": ApplyConfig(data); break;
            case "context.changed": ApplyContext(data); break;
            case "media.state": ApplyMedia(data); break;
            case "calendar.state": ApplyCalendar(data); break;
            case "agent.event": AddAgentEvent(data); break;
            case "alert": RaiseAlert(data); break;
            case "state.update": ApplyStateUpdate(data); break;
            case "audio.sessions": ApplyAudioSessions(data); break;
        }
    }

    private void ApplyAudioSessions(JsonElement data)
    {
        if (data.ValueKind == JsonValueKind.Object && data.TryGetProperty("apps", out var apps))
        {
            AudioSessions = apps.Deserialize<List<AudioSessionInfo>>(Json.Options) ?? [];
        }
    }

    private void ApplyStateUpdate(JsonElement data)
    {
        if (data.ValueKind != JsonValueKind.Object) return;
        var key = data.TryGetProperty("key", out var k) ? k.GetString() ?? "" : "";
        if (!data.TryGetProperty("value", out var value)) return;
        if (key == "audio.master" && value.TryGetDouble(out var volume)) MasterVolume = volume;
    }

    private void RaiseAlert(JsonElement data)
    {
        var alert = data.Deserialize<AlertInfo>(Json.Options);
        if (alert is not null) Alert?.Invoke(alert);
    }

    public void SetConnected(bool connected)
    {
        CoreConnected = connected;
        ConnectedChanged?.Invoke();
    }
}
