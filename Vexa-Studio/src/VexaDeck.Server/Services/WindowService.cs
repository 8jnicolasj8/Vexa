using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace VexaDeck.Server.Services;

internal sealed record DeskWindowInfo(long Hwnd, string Title, string Process, string Path, string? Icon, bool IsForeground);

/// <summary>Top-level visible windows for VexaDesk (taskbar "Otras ventanas" and Studio).</summary>
internal static class WindowService
{
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    private const int GwlExStyle = -20;
    private const int GwlStyle = -16;
    private const long WsExToolWindow = 0x00000080L;
    private const long WsVisible = 0x10000000L;

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int maxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int index);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder className, int maxCount);

    public static IReadOnlyList<DeskWindowInfo> List(Func<string, string?>? iconResolver = null)
    {
        var list = new List<DeskWindowInfo>();
        var foreground = GetForegroundWindow();
        EnumWindows((hWnd, _) =>
        {
            try
            {
                if (!IsWindowVisible(hWnd)) return true;
                var style = GetWindowLongPtr(hWnd, GwlStyle).ToInt64();
                var exStyle = GetWindowLongPtr(hWnd, GwlExStyle).ToInt64();
                if ((style & WsVisible) == 0) return true;
                if ((exStyle & WsExToolWindow) != 0) return true;

                var length = GetWindowTextLength(hWnd);
                if (length <= 0) return true;
                var title = new StringBuilder(length + 2);
                GetWindowText(hWnd, title, title.Capacity);
                var text = title.ToString().Trim();
                if (text.Length == 0) return true;

                var className = new StringBuilder(128);
                GetClassName(hWnd, className, className.Capacity);
                if (className.ToString() is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Button") return true;

                GetWindowThreadProcessId(hWnd, out var processId);
                if (processId == 0) return true;
                string processName = "";
                string path = "";
                try
                {
                    using var process = Process.GetProcessById((int)processId);
                    processName = process.ProcessName.ToLowerInvariant() + ".exe";
                    try { path = process.MainModule?.FileName ?? ""; } catch { }
                }
                catch { return true; }
                if (processName is "vexastudio.exe" or "vexadesk.exe" or "textinputhost.exe") return true;

                var icon = string.IsNullOrEmpty(path) || iconResolver is null ? null : iconResolver(path);
                list.Add(new DeskWindowInfo(hWnd.ToInt64(), text, processName, path, icon, hWnd == foreground));
                return true;
            }
            catch { return true; }
        }, IntPtr.Zero);
        return list.OrderByDescending(item => item.IsForeground).ThenBy(item => item.Title, StringComparer.CurrentCultureIgnoreCase).ToList();
    }
}
