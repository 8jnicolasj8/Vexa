using System.IO;
using System.Reflection;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VexaDesk.Index;

/// <summary>
/// In-memory app index: Start Menu shortcuts (user and machine) plus packaged
/// apps from shell:AppsFolder. Built in the background, refreshed when the
/// Start Menu folders change. No database, no file indexing.
/// </summary>
public sealed class AppIndexer
{
    private readonly object _lock = new();
    private List<AppEntry> _entries = [];
    private FileSystemWatcher? _userWatcher;
    private FileSystemWatcher? _machineWatcher;

    public IReadOnlyList<AppEntry> Entries
    {
        get { lock (_lock) return _entries.ToList(); }
    }

    public event Action? Changed;

    public void Start()
    {
        Task.Run(Rebuild);
        try
        {
            var common = Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu);
            var user = Environment.GetFolderPath(Environment.SpecialFolder.StartMenu);
            _machineWatcher = Watch(Path.Combine(common, "Programs"));
            _userWatcher = Watch(Path.Combine(user, "Programs"));
        }
        catch { }
    }

    private FileSystemWatcher? Watch(string path)
    {
        if (!Directory.Exists(path)) return null;
        var watcher = new FileSystemWatcher(path, "*.lnk")
        {
            IncludeSubdirectories = true,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.DirectoryName,
            EnableRaisingEvents = true
        };
        var timer = new System.Threading.Timer(_ => Rebuild(), null, Timeout.Infinite, Timeout.Infinite);
        void Schedule(object? s, FileSystemEventArgs e) => timer.Change(1500, Timeout.Infinite);
        watcher.Created += Schedule;
        watcher.Deleted += Schedule;
        watcher.Changed += Schedule;
        watcher.Renamed += (s, e) => timer.Change(1500, Timeout.Infinite);
        return watcher;
    }

    public void Rebuild()
    {
        var result = new List<AppEntry>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        AddStartMenu(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), result, seen);
        AddStartMenu(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), result, seen);
        AddPackagedApps(result, seen);
        lock (_lock) _entries = result.OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        Changed?.Invoke();
    }

    private static void AddStartMenu(string root, List<AppEntry> entries, HashSet<string> seen)
    {
        if (string.IsNullOrWhiteSpace(root)) return;
        var programs = Path.Combine(root, "Programs");
        if (!Directory.Exists(programs)) return;
        try
        {
            foreach (var file in Directory.EnumerateFiles(programs, "*.lnk", SearchOption.AllDirectories))
            {
                var name = Path.GetFileNameWithoutExtension(file);
                if (string.IsNullOrWhiteSpace(name)) continue;
                var lower = name.ToLowerInvariant();
                if (lower.Contains("uninstall") || lower.Contains("desinstalar") || lower.Contains("readme") || lower.Contains("ayuda") || lower.Contains("help")) continue;
                if (!seen.Add(name)) continue;
                entries.Add(new AppEntry { Name = name, Launch = file, Source = "startmenu" });
            }
        }
        catch { }
    }

    private static void AddPackagedApps(List<AppEntry> entries, HashSet<string> seen)
    {
        try
        {
            var shellType = Type.GetTypeFromProgID("Shell.Application");
            if (shellType is null) return;
            var shell = Activator.CreateInstance(shellType);
            if (shell is null) return;
            var ns = shellType.InvokeMember("Namespace", BindingFlags.InvokeMethod, null, shell, ["shell:AppsFolder"]);
            if (ns is null) return;
            var items = ns.GetType().InvokeMember("Items", BindingFlags.InvokeMethod, null, ns, null);
            if (items is null) return;
            var count = Convert.ToInt32(items.GetType().InvokeMember("Count", BindingFlags.GetProperty, null, items, null));
            for (var i = 0; i < Math.Min(count, 600); i++)
            {
                try
                {
                    var item = items.GetType().InvokeMember("Item", BindingFlags.InvokeMethod, null, items, [i]);
                    if (item is null) continue;
                    var name = Convert.ToString(item.GetType().InvokeMember("Name", BindingFlags.GetProperty, null, item, null)) ?? "";
                    var aumid = Convert.ToString(item.GetType().InvokeMember("Path", BindingFlags.GetProperty, null, item, null)) ?? "";
                    if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(aumid)) continue;
                    if (aumid.Contains("!Microsoft.WindowsStore") || name.Contains("Web Experience", StringComparison.OrdinalIgnoreCase)) continue;
                    if (!seen.Add(name)) continue;
                    entries.Add(new AppEntry { Name = name, Launch = aumid, Aumid = aumid, Source = "apps" });
                }
                catch { }
            }
        }
        catch { }
    }
}

public static class ShellIcons
{
    private const uint SiiGBFIconOnly = 0x4;
    private const uint SiiGBFBiggerSizeOk = 0x1;

    [System.Runtime.InteropServices.ComImport]
    [System.Runtime.InteropServices.Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
    [System.Runtime.InteropServices.InterfaceType(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        void GetImage(SizeStruct size, uint flags, out IntPtr phbm);
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    public struct SizeStruct { public int cx; public int cy; }

    [System.Runtime.InteropServices.DllImport("shell32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, PreserveSig = false)]
    private static extern IShellItemImageFactory SHCreateItemFromParsingName(string path, IntPtr bindCtx, ref Guid riid);

    [System.Runtime.InteropServices.DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    public static ImageSource? GetIcon(string? pathOrAumid, int size = 32)
    {
        if (string.IsNullOrWhiteSpace(pathOrAumid)) return null;
        try
        {
            var iid = typeof(IShellItemImageFactory).GUID;
            var factory = SHCreateItemFromParsingName(pathOrAumid, IntPtr.Zero, ref iid);
            factory.GetImage(new SizeStruct { cx = size, cy = size }, SiiGBFBiggerSizeOk | SiiGBFIconOnly, out var hbitmap);
            if (hbitmap == IntPtr.Zero) return null;
            try
            {
                var source = System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(
                    hbitmap, IntPtr.Zero, System.Windows.Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                source.Freeze();
                return source;
            }
            finally { DeleteObject(hbitmap); }
        }
        catch { return null; }
    }
}
