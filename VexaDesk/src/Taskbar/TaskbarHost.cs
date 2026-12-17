using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Interop;

namespace VexaDesk.Taskbar;

public sealed record TaskbarRecovery(bool OriginallyVisible, int Left, int Top, int Width, int Height);

/// <summary>
/// Owns hiding/restoring the native taskbar (primary monitor only) and the
/// AppBar registration that reserves the bottom strip for maximized windows.
/// Restore is always called before hiding and on every exit path.
/// </summary>
public sealed class TaskbarHost : IDisposable
{
    private const uint AbmNew = 0x00000000;
    private const uint AbmRemove = 0x00000001;
    private const uint AbmQueryPos = 0x00000002;
    private const uint AbmSetPos = 0x00000003;
    private const uint AbeLeft = 0;
    private const uint AbeTop = 1;
    private const uint AbeRight = 2;
    private const uint AbeBottom = 3;

    [StructLayout(LayoutKind.Sequential)]
    private struct AppBarData
    {
        public int cbSize;
        public IntPtr hWnd;
        public uint uCallbackMessage;
        public uint uEdge;
        public Native.RECT rc;
        public IntPtr lParam;
    }

    [DllImport("shell32.dll")]
    private static extern IntPtr SHAppBarMessage(uint dwMessage, ref AppBarData data);

    private readonly string _dataDir;
    private string RecoveryPath => Path.Combine(_dataDir, "desk-taskbar-recovery.json");
    private bool _appBar;
    private IntPtr _barHwnd;
    private int _barHeight;
    private bool _nativeHidden;

    public TaskbarHost(string dataDir) => _dataDir = dataDir;

    public void HideNativeTaskbar()
    {
        try
        {
            var tray = Native.FindWindow("Shell_TrayWnd", null);
            if (tray == IntPtr.Zero) return;
            Native.GetWindowRect(tray, out var rect);
            var visible = Native.IsWindowVisible(tray);
            var state = new TaskbarRecovery(visible, rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);
            Directory.CreateDirectory(_dataDir);
            File.WriteAllText(RecoveryPath, JsonSerializer.Serialize(state, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
            Native.ShowWindow(tray, Native.SwHide);
            _nativeHidden = true;
            _tray = tray;
        }
        catch { }
    }

    private IntPtr _tray;

    public void ShowNativeTaskbar()
    {
        if (_tray == IntPtr.Zero) _tray = Native.FindWindow("Shell_TrayWnd", null);
        if (_tray != IntPtr.Zero) Native.ShowWindow(_tray, Native.SwShow);
    }

    public void HideNativeAgain()
    {
        if (_nativeHidden)
        {
            if (_tray == IntPtr.Zero) _tray = Native.FindWindow("Shell_TrayWnd", null);
            if (_tray != IntPtr.Zero) Native.ShowWindow(_tray, Native.SwHide);
        }
    }

    public void RestoreNativeTaskbar()
    {
        try
        {
            // No recovery file means the native taskbar was never hidden.
            if (!File.Exists(RecoveryPath)) { _nativeHidden = false; return; }
            TaskbarRecovery? state = null;
            try { state = JsonSerializer.Deserialize<TaskbarRecovery>(File.ReadAllText(RecoveryPath), new JsonSerializerOptions(JsonSerializerDefaults.Web)); }
            catch { }
            try { File.Delete(RecoveryPath); } catch { }
            _nativeHidden = false;
            if (state is not null && !state.OriginallyVisible) return;
            var tray = Native.FindWindow("Shell_TrayWnd", null);
            if (tray != IntPtr.Zero) Native.ShowWindow(tray, Native.SwShow);
        }
        catch { }
    }

    /// <summary>
    /// Explorer restarted: the old tray handle is gone and the AppBar registration
    /// is lost. Register again and hide the new native taskbar.
    /// </summary>
    public void RehideAfterExplorerRestart()
    {
        _tray = IntPtr.Zero;
        if (_appBar && _barHwnd != IntPtr.Zero && _barHeight > 0)
        {
            _appBar = false;
            RegisterAppBar(_barHwnd, _barHeight);
        }
        if (_nativeHidden) HideNativeTaskbar();
    }

    public void RegisterAppBar(IntPtr hwnd, int height)
    {
        try
        {
            _barHwnd = hwnd;
            _barHeight = height;
            var bounds = Native.PrimaryBounds();
            var data = new AppBarData
            {
                cbSize = Marshal.SizeOf<AppBarData>(),
                hWnd = hwnd,
                uCallbackMessage = 0,
                rc = new Native.RECT { Left = (int)bounds.Left, Top = (int)(bounds.Top + bounds.Height - height), Right = (int)(bounds.Left + bounds.Width), Bottom = (int)(bounds.Top + bounds.Height) }
            };
            SHAppBarMessage(AbmNew, ref data);
            _appBar = true;
            data.uEdge = AbeBottom;
            SHAppBarMessage(AbmQueryPos, ref data);
            data.rc.Top = data.rc.Bottom - height;
            SHAppBarMessage(AbmSetPos, ref data);
        }
        catch { }
    }

    public void UnregisterAppBar()
    {
        if (!_appBar) return;
        try
        {
            var data = new AppBarData { cbSize = Marshal.SizeOf<AppBarData>(), hWnd = _barHwnd };
            SHAppBarMessage(AbmRemove, ref data);
        }
        catch { }
        _appBar = false;
    }

    public void Dispose()
    {
        UnregisterAppBar();
        RestoreNativeTaskbar();
    }
}
