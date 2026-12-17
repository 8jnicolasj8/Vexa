using System.Runtime.InteropServices;
using System.Text.Json;

namespace VexaDeck.Server.Services;

/// <summary>
/// Restores the native Windows taskbar when VexaDesk dies or closes badly.
/// The recovery file is written by VexaDesk before hiding anything.
/// </summary>
internal static class TaskbarRecovery
{
    private const int SwShow = 5;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string? className, string? windowName);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    public static string RecoveryPath(string dataDir) => Path.Combine(dataDir, "desk-taskbar-recovery.json");

    public static void WriteState(string dataDir, TaskbarRecoveryState state)
    {
        try
        {
            Directory.CreateDirectory(dataDir);
            File.WriteAllText(RecoveryPath(dataDir), JsonSerializer.Serialize(state, JsonOptions));
        }
        catch { }
    }

    public static TaskbarRecoveryState? ReadState(string dataDir)
    {
        try
        {
            var path = RecoveryPath(dataDir);
            if (!File.Exists(path)) return null;
            return JsonSerializer.Deserialize<TaskbarRecoveryState>(File.ReadAllText(path), JsonOptions);
        }
        catch { return null; }
    }

    public static bool Restore(string dataDir)
    {
        // No recovery file means VexaDesk never hid the native taskbar.
        if (!File.Exists(RecoveryPath(dataDir))) return false;
        var state = ReadState(dataDir);
        try { File.Delete(RecoveryPath(dataDir)); } catch { }
        if (state is not null && !state.OriginallyVisible) return true;
        var hwnd = FindWindow("Shell_TrayWnd", null);
        if (hwnd == IntPtr.Zero) return false;
        ShowWindow(hwnd, SwShow);
        return true;
    }
}

internal sealed record TaskbarRecoveryState(bool OriginallyVisible, int Left, int Top, int Width, int Height);
