using System.Diagnostics;

namespace VexaDeck.Server.Services;

/// <summary>
/// Launches and watches VexaDesk.exe. Restarts at most 3 times in 60 seconds.
/// When the process dies, restores the Windows taskbar before anything else.
/// </summary>
internal sealed class DeskSupervisor : IDisposable
{
    private readonly string _dataDir;
    private readonly ConfigService _config;
    private readonly DeskTokenService _deskTokens;
    private readonly object _lock = new();
    private Process? _process;
    private readonly List<DateTimeOffset> _restarts = [];
    private System.Threading.Timer? _timer;
    private bool _desired;
    private bool _disposed;

    public DeskSupervisor(string dataDir, ConfigService config, DeskTokenService deskTokens)
    {
        _dataDir = dataDir;
        _config = config;
        _deskTokens = deskTokens;
    }

    public static string InstallDir => AppContext.BaseDirectory;
    public static string ExePath => Path.Combine(InstallDir, "VexaDesk.exe");
    public static string InstalledExePath => Path.GetFullPath(ExePath);
    public bool IsInstalled => File.Exists(ExePath);

    public bool IsRunning
    {
        get
        {
            lock (_lock)
            {
                try { return _process is { HasExited: false }; }
                catch { return false; }
            }
        }
    }

    public int? Pid
    {
        get
        {
            lock (_lock)
            {
                try { return _process is { HasExited: false } ? _process.Id : null; }
                catch { return null; }
            }
        }
    }

    public string? LastError { get; private set; }

    public void StartWatching()
    {
        _desired = _config.Read().Desk.Enabled;
        if (_desired) Start();
        _timer = new System.Threading.Timer(_ => Tick(), null, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2));
    }

    public void SetEnabled(bool enabled)
    {
        _desired = enabled;
        if (enabled) Start();
        else Stop();
    }

    public bool Start()
    {
        lock (_lock)
        {
            if (!IsInstalled) { LastError = "VexaDesk no está instalado."; return false; }
            if (_process is { HasExited: false }) return true;
            var now = DateTimeOffset.UtcNow;
            _restarts.RemoveAll(at => now - at > TimeSpan.FromSeconds(60));
            if (_restarts.Count >= 3) { LastError = "Demasiados reinicios de VexaDesk en 60 s; se detuvo el reintento."; return false; }
            try
            {
                var info = new ProcessStartInfo(ExePath)
                {
                    UseShellExecute = false,
                    WorkingDirectory = InstallDir,
                    Arguments = $"--data-dir \"{_dataDir}\""
                };
                info.Environment["VEXA_DESK_TOKEN"] = _deskTokens.EnsureToken();
                info.Environment["VEXA_DATA_DIR"] = _dataDir;
                var process = Process.Start(info);
                if (process is null) { LastError = "No se pudo iniciar VexaDesk."; return false; }
                _process = process;
                _restarts.Add(now);
                LastError = null;
                process.EnableRaisingEvents = true;
                process.Exited += (_, _) => OnProcessExited(process);
                return true;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                return false;
            }
        }
    }

    public void Stop()
    {
        _desired = false;
        Process? process;
        lock (_lock) { process = _process; _process = null; }
        if (process is null) return;
        try
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
        }
        catch { }
        RestoreViaDesk();
        TaskbarRecovery.Restore(_dataDir);
    }

    /// <summary>F6: runs `VexaDesk.exe --restore-taskbar`, reusing VexaDesk's own restore path.</summary>
    private void RestoreViaDesk()
    {
        try
        {
            if (!File.Exists(ExePath)) return;
            using var restore = Process.Start(new ProcessStartInfo(ExePath)
            {
                UseShellExecute = false,
                WorkingDirectory = InstallDir,
                Arguments = "--restore-taskbar",
                CreateNoWindow = true
            });
            // Wait until the restore process exits so the caller does not
            // continue (or the Core does not quit) with the taskbar still hidden.
            restore?.WaitForExit();
        }
        catch { }
    }

    public void Restart()
    {
        var wasDesired = _desired || _config.Read().Desk.Enabled;
        Stop();
        if (wasDesired) { _desired = true; _restarts.Clear(); Start(); }
    }

    private void OnProcessExited(Process process)
    {
        lock (_lock)
        {
            if (!ReferenceEquals(_process, process)) return;
            _process = null;
        }
        // The taskbar must come back even if VexaDesk crashed.
        RestoreViaDesk();
        TaskbarRecovery.Restore(_dataDir);
        if (_desired && !_disposed)
        {
            // A normal exit requested by the user stops the watch; a crash retries.
            if (_config.Read().Desk.Enabled && !File.Exists(Path.Combine(_dataDir, "desk.stop")))
            {
                Task.Delay(1500).ContinueWith(_ => { if (_desired && !_disposed) Start(); });
            }
        }
    }

    private void Tick()
    {
        if (_disposed) return;
        try
        {
            var enabled = _config.Read().Desk.Enabled;
            if (enabled && !_desired) { _desired = true; Start(); }
            else if (!enabled && _desired) { _desired = false; Stop(); }
        }
        catch { }
    }

    public void Dispose()
    {
        _disposed = true;
        _timer?.Dispose();
        _timer = null;
        Process? process;
        lock (_lock) { process = _process; _process = null; }
        try { if (process is { HasExited: false }) process.Kill(entireProcessTree: true); } catch { }
        RestoreViaDesk();
        TaskbarRecovery.Restore(_dataDir);
    }
}
