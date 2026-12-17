using VexaDesk;

namespace VexaDesk.Island;

public enum BannerKind
{
    Music = 10,
    CalendarEvent = 20,
    PomodoroPhase = 30,
    AgentDone = 40,
    AgentError = 50,
    CriticalAlert = 60
}

public sealed record IslandBanner(Guid Id, BannerKind Kind, string Text, bool Persistent = false, string? Tool = null, string? Status = null, bool Estimated = false, DateTimeOffset? At = null)
{
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// One banner at a time, FIFO within the same priority. A critical alert stays
/// until the user acknowledges it.
/// </summary>
public sealed class IslandBannerQueue
{
    private readonly List<IslandBanner> _items = [];
    private readonly object _lock = new();

    public IslandBanner? Current { get; private set; }
    public int Count { get { lock (_lock) return _items.Count; } }

    public void Enqueue(IslandBanner banner)
    {
        lock (_lock)
        {
            _items.Add(banner);
            if (Current is null)
            {
                Current = PopBest();
            }
            else if (!Current.Persistent && banner.Kind > Current.Kind)
            {
                // A more important banner preempts the current one; the old one goes back to the queue.
                _items.Add(Current);
                Current = PopBest();
            }
        }
    }

    public IslandBanner? Next()
    {
        lock (_lock)
        {
            if (Current is not null) return Current;
            Current = PopBest();
            return Current;
        }
    }

    public void CompleteCurrent(bool force = false)
    {
        lock (_lock)
        {
            if (Current is { Persistent: true } && !force) return;
            Current = null;
            Current = PopBest();
        }
    }

    public void Clear()
    {
        lock (_lock) { _items.Clear(); Current = null; }
    }

    private IslandBanner? PopBest()
    {
        if (_items.Count == 0) return null;
        var best = _items.OrderByDescending(item => item.Kind).ThenBy(item => item.CreatedAt).First();
        _items.Remove(best);
        return best;
    }
}

/// <summary>Pomodoro timer: focus / break / long break with configured durations.</summary>
public sealed class PomodoroTimer
{
    private readonly DeskPomodoro _config;
    public bool Running { get; private set; }
    public bool IsBreak { get; private set; }
    public int CompletedFocus { get; private set; }
    public int RemainingSeconds { get; private set; }
    public string PhaseName => !IsBreak ? "Concentración" : (CompletedFocus % Math.Max(1, _config.Cycles) == 0 ? "Descanso largo" : "Descanso");

    public PomodoroTimer(DeskPomodoro config)
    {
        _config = config;
        RemainingSeconds = Math.Max(1, config.FocusMin) * 60;
    }

    public void Start() => Running = true;
    public void Pause() => Running = false;

    public void Skip()
    {
        AdvancePhase();
    }

    public void Reset()
    {
        Running = false;
        IsBreak = false;
        CompletedFocus = 0;
        RemainingSeconds = Math.Max(1, _config.FocusMin) * 60;
    }

    public void Configure(DeskPomodoro config)
    {
        if (ReferenceEquals(_config, config)) return;
        _config.FocusMin = config.FocusMin;
        _config.BreakMin = config.BreakMin;
        _config.LongBreakMin = config.LongBreakMin;
        _config.Cycles = config.Cycles;
        if (!Running) RemainingSeconds = Math.Max(1, config.FocusMin) * 60;
    }

    /// <summary>Advances one second. Returns the ended phase when it finishes, otherwise null.</summary>
    public string? Tick()
    {
        if (!Running) return null;
        RemainingSeconds--;
        if (RemainingSeconds > 0) return null;
        var ended = PhaseName;
        AdvancePhase();
        return ended;
    }

    private void AdvancePhase()
    {
        if (!IsBreak)
        {
            CompletedFocus++;
            IsBreak = true;
            var longBreak = CompletedFocus % Math.Max(1, _config.Cycles) == 0;
            RemainingSeconds = Math.Max(1, longBreak ? _config.LongBreakMin : _config.BreakMin) * 60;
        }
        else
        {
            IsBreak = false;
            RemainingSeconds = Math.Max(1, _config.FocusMin) * 60;
        }
    }
}

/// <summary>
/// Backup detection for AI agents: when a known process was active and its CPU
/// stays below the threshold for idleSeconds, it emits one "estimated" event.
/// </summary>
public sealed class AgentIdleDetector
{
    private sealed class AgentState
    {
        public bool WasActive;
        public DateTimeOffset? IdleSince;
        public DateTimeOffset LastEmit;
        public bool Emitted;
    }

    private readonly Dictionary<string, AgentState> _states = new(StringComparer.OrdinalIgnoreCase);
    private const double ActiveThreshold = 1.0;

    public bool Emitted { get; private set; }
    public string? LastToolId { get; private set; }

    /// <summary>Pure evaluation for one known tool. Returns true exactly once per idle period.</summary>
    public bool Evaluate(string toolId, bool running, double cpuPercent, DateTimeOffset now, int idleSeconds)
    {
        if (!_states.TryGetValue(toolId, out var state))
        {
            state = new AgentState();
            _states[toolId] = state;
        }
        if (!running)
        {
            state.WasActive = false;
            state.IdleSince = null;
            state.Emitted = false;
            return false;
        }
        if (cpuPercent >= ActiveThreshold)
        {
            state.WasActive = true;
            state.IdleSince = null;
            state.Emitted = false;
            return false;
        }
        if (!state.WasActive) return false;
        state.IdleSince ??= now;
        if (state.Emitted) return false;
        if ((now - state.IdleSince.Value).TotalSeconds < Math.Max(1, idleSeconds)) return false;
        state.Emitted = true;
        state.LastEmit = now;
        Emitted = true;
        LastToolId = toolId;
        return true;
    }

    public void Reset(string toolId)
    {
        if (_states.TryGetValue(toolId, out var state)) { state.Emitted = false; state.IdleSince = null; state.WasActive = true; }
    }
}
