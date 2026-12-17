using System.IO;
using System.Windows;
using System.Windows.Threading;
using VexaDesk.Index;
using VexaDesk.Input;
using VexaDesk.Island;
using VexaDesk.Launcher;
using VexaDesk.Taskbar;

namespace VexaDesk;

public static class Program
{
    private static Mutex? _mutex;

    [STAThread]
    public static void Main(string[] args)
    {
        _mutex = new Mutex(true, "VexaDesk.SingleInstance", out var createdNew);
        if (!createdNew) return;

        var dataDir = ResolveDataDir(args);
        var token = Environment.GetEnvironmentVariable("VEXA_DESK_TOKEN");
        var tokenIndex = Array.IndexOf(args, "--token");
        if (tokenIndex >= 0 && tokenIndex + 1 < args.Length) token = args[tokenIndex + 1];

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        try
        {
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/VexaDesk;component/Theme/VexaTheme.xaml", UriKind.Absolute)
            });
        }
        catch { }

        var state = new DeskState();
        using var core = new CoreClient(token);
        var indexer = new AppIndexer();
        indexer.Start();

        var host = new TaskbarHost(dataDir);
        TaskbarWindow? taskbar = null;
        LauncherWindow? launcher = null;
        IslandWindow? island = null;
        var hotkeys = new List<GlobalHotkey>();
        string? registeredLauncherHotkey = null;
        Window? messageWindow = null;

        void EnsureTaskbar()
        {
            if (state.Desk.Taskbar.Enabled && taskbar is null)
            {
                taskbar = new TaskbarWindow(state, core, host);
                taskbar.Show();
            }
            else if (!state.Desk.Taskbar.Enabled && taskbar is not null)
            {
                taskbar.Close();
                taskbar = null;
            }
        }

        void RegisterHotkeys()
        {
            if (messageWindow is null) return;
            var wanted = state.Desk.Launcher.Hotkey;
            if (hotkeys.Count > 0 && wanted == registeredLauncherHotkey) return;
            registeredLauncherHotkey = wanted;
            foreach (var hotkey in hotkeys) hotkey.Dispose();
            hotkeys.Clear();
            var hwnd = new System.Windows.Interop.WindowInteropHelper(messageWindow).Handle;
            if (HotkeyParser.TryParse(wanted, out var modifiers, out var vk))
            {
                hotkeys.Add(new GlobalHotkey(hwnd, 0x1001, modifiers, vk, () => app.Dispatcher.BeginInvoke(() => launcher?.Toggle())));
            }
            // Emergency: Ctrl+Alt+Shift+T restores the native taskbar and exits VexaDesk.
            if (HotkeyParser.TryParse("Ctrl+Alt+Shift+T", out var emergencyMods, out var emergencyVk))
            {
                hotkeys.Add(new GlobalHotkey(hwnd, 0x1002, emergencyMods, emergencyVk, () =>
                {
                    host.RestoreNativeTaskbar();
                    app.Shutdown();
                }));
            }
        }

        app.DispatcherUnhandledException += (_, _) => { host.RestoreNativeTaskbar(); };
        AppDomain.CurrentDomain.ProcessExit += (_, _) => { try { host.RestoreNativeTaskbar(); } catch { } };

        app.Startup += (_, _) =>
        {
            // Hidden window that owns the message loop for the global hotkeys.
            messageWindow = new Window
            {
                Width = 1,
                Height = 1,
                Left = -10000,
                Top = -10000,
                ShowInTaskbar = false,
                ShowActivated = false,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Opacity = 0
            };
            messageWindow.Show();

            launcher = new LauncherWindow(state, core, indexer);
            island = new IslandWindow(state, core);
            RegisterHotkeys();
            EnsureTaskbar();

            state.DeskChanged += () =>
            {
                app.Dispatcher.BeginInvoke(() => { RegisterHotkeys(); EnsureTaskbar(); });
            };
            core.ConnectionChanged += connected =>
            {
                app.Dispatcher.BeginInvoke(() => state.SetConnected(connected));
                if (connected)
                {
                    _ = Task.Run(async () =>
                    {
                        var apps = await core.GetAppsAsync();
                        if (apps.Count > 0) app.Dispatcher.BeginInvoke(() => state.Apps = apps);
                    });
                }
            };
            core.Message += (type, data) => app.Dispatcher.BeginInvoke(() => state.HandleMessage(type, data));
            core.Start();
        };

        app.Exit += (_, _) =>
        {
            foreach (var hotkey in hotkeys) hotkey.Dispose();
            try { if (taskbar is not null) taskbar.Close(); } catch { }
            host.Dispose();
            core.Dispose();
            try { _mutex.ReleaseMutex(); } catch { }
        };

        app.Run();
    }

    private static string ResolveDataDir(string[] args)
    {
        for (var i = 0; i < args.Length - 1; i++)
            if (args[i].Equals("--data-dir", StringComparison.OrdinalIgnoreCase))
                return Path.GetFullPath(args[i + 1]);
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(appData, "Vexa");
    }
}
