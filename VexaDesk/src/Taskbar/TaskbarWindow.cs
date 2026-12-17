using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using VexaDesk.Radios;
using Windows.Devices.Radios;

namespace VexaDesk.Taskbar;

/// <summary>
/// Own taskbar (56 px high, 40 px icons, 65 px central button) on the primary
/// monitor. Shows the apps of the active deck/mode, Start, clock, tray peek,
/// "Otras ventanas" and the central panel (Network, Mixer, Summary).
/// </summary>
public sealed class TaskbarWindow : Window
{
    private const int BarHeight = 56;
    private const int WindowHeight = 68;
    private readonly DeskState _state;
    private readonly CoreClient _core;
    private readonly TaskbarHost _host;
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer _trayTimer = new() { Interval = TimeSpan.FromSeconds(8) };
    private readonly Border _bar;
    private readonly StackPanel _appsPanel;
    private readonly StackPanel _leftPanel;
    private readonly TextBlock _clockText;
    private Window? _popup;
    private string? _popupTitle;
    private long _panelClosedAt;
    private uint _taskbarCreatedMessage;
    private HwndSource? _source;

    public TaskbarWindow(DeskState state, CoreClient core, TaskbarHost host)
    {
        _state = state;
        _core = core;
        _host = host;
        Title = "VexaDesk Taskbar";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        ShowActivated = false;
        Height = WindowHeight;
        Width = 700;

        _leftPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        _appsPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        _clockText = new TextBlock
        {
            Foreground = ResourceBrush("VexaText2Brush", "#A3ABBA"),
            FontFamily = new FontFamily("Geist Mono, Consolas"),
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 8, 0)
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.Children.Add(_leftPanel);
        Grid.SetColumn(_appsPanel, 1);
        grid.Children.Add(_appsPanel);
        Grid.SetColumn(_clockText, 2);
        grid.Children.Add(_clockText);
        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(TaskbarButton("Otras", "Otras ventanas", ShowOtherWindows, 54, 40));
        right.Children.Add(TaskbarButton("Bandeja", "Mostrar la bandeja 8 s", ShowTrayPeek, 62, 40));
        Grid.SetColumn(right, 3);
        grid.Children.Add(right);

        _bar = new Border
        {
            Background = ResourceBrush("VexaSurface1Brush", "#14161B"),
            BorderBrush = ResourceBrush("VexaHairlineBrush", "#2C313B"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(28),
            Height = BarHeight,
            VerticalAlignment = VerticalAlignment.Bottom,
            Child = grid
        };
        Content = _bar;

        Loaded += (_, _) =>
        {
            Native.MakeToolWindow(this, noActivate: false, topmost: true);
            var hwnd = new WindowInteropHelper(this).Handle;
            _host.RegisterAppBar(hwnd, WindowHeight);
            _host.HideNativeTaskbar();
            // Explorer broadcasts "TaskbarCreated" when it recreates the native taskbar.
            _taskbarCreatedMessage = Native.RegisterWindowMessage("TaskbarCreated");
            _source = HwndSource.FromHwnd(hwnd);
            _source?.AddHook(WndProc);
            Position();
            Rebuild();
        };
        Closing += (_, _) =>
        {
            _source?.RemoveHook(WndProc);
            _source = null;
            _host.UnregisterAppBar();
            _host.RestoreNativeTaskbar();
        };

        _state.ContextChanged += OnStateChanged;
        _state.DeskChanged += OnStateChanged;
        Closed += (_, _) =>
        {
            _state.ContextChanged -= OnStateChanged;
            _state.DeskChanged -= OnStateChanged;
            _clock.Stop();
            _trayTimer.Stop();
        };
        _clock.Tick += (_, _) => UpdateClock();
        _trayTimer.Tick += (_, _) => { _trayTimer.Stop(); _host.HideNativeAgain(); };
        _clock.Start();
        UpdateClock();
    }

    private void OnStateChanged() => Dispatcher.BeginInvoke(Rebuild);

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (_taskbarCreatedMessage != 0 && (uint)msg == _taskbarCreatedMessage)
        {
            _host.RehideAfterExplorerRestart();
            Position();
        }
        return IntPtr.Zero;
    }

    private void Position()
    {
        var bounds = Native.PrimaryBounds();
        Width = Math.Clamp(ContentWidth(), 560, Math.Max(560, bounds.Width - 40));
        Left = bounds.Left + (bounds.Width - Width) / 2;
        Top = bounds.Bottom - WindowHeight;
    }

    private double ContentWidth()
    {
        var apps = _state.Context.TaskbarApps.Count;
        return 54 + apps * 46 + 70 + 140 + 120 + 20;
    }

    private void Rebuild()
    {
        _leftPanel.Children.Clear();
        var start = new Button
        {
            Content = "⊞",
            Width = 40,
            Height = 40,
            FontSize = 18,
            Margin = new Thickness(12, 0, 4, 8),
            VerticalAlignment = VerticalAlignment.Bottom,
            Background = Brushes.Transparent,
            Foreground = ResourceBrush("VexaTextBrush", "#EEF0F4"),
            BorderThickness = new Thickness(0),
            Cursor = Cursors.Hand,
            ToolTip = "Inicio"
        };
        start.Click += (_, _) => Native.SendWindowsKey();
        _leftPanel.Children.Add(start);

        _appsPanel.Children.Clear();
        var entries = ResolveTaskbarEntries();
        foreach (var entry in entries)
        {
            _appsPanel.Children.Add(BuildAppButton(entry));
        }
        // Central 65 px button, protrudes 12 px above the bar.
        var central = new Button
        {
            Width = 65,
            Height = 65,
            Margin = new Thickness(10, 0, 10, 0),
            VerticalAlignment = VerticalAlignment.Bottom,
            Background = ResourceBrush("VexaSurface2Brush", "#1C1F26"),
            BorderBrush = AccentBrush(),
            BorderThickness = new Thickness(2),
            Cursor = Cursors.Hand,
            ToolTip = "Red, mezclador y resumen",
            Content = new TextBlock { Text = "●", FontSize = 18, Foreground = AccentBrush() }
        };
        central.Click += (_, _) => ToggleCentralPanel();
        // Central button sits after the first two apps (or at the end if there are fewer).
        _appsPanel.Children.Insert(Math.Min(2, entries.Count), central);
        UpdateClock();
        Position();
    }

    private List<AppEntry> ResolveTaskbarEntries()
    {
        var values = _state.Context.TaskbarApps.Count > 0
            ? _state.Context.TaskbarApps
            : _state.Desk.Taskbar.DefaultApps ?? [];
        var result = new List<AppEntry>();
        foreach (var value in values)
        {
            if (string.IsNullOrWhiteSpace(value)) continue;
            var match = _state.Apps.FirstOrDefault(app =>
                app.Launch.Equals(value, StringComparison.OrdinalIgnoreCase)
                || app.Aumid?.Equals(value, StringComparison.OrdinalIgnoreCase) == true
                || app.Name.Equals(value, StringComparison.OrdinalIgnoreCase)
                || System.IO.Path.GetFileName(app.Launch).Equals(value, StringComparison.OrdinalIgnoreCase));
            if (match is not null) { result.Add(match); continue; }
            result.Add(new AppEntry { Name = System.IO.Path.GetFileNameWithoutExtension(value), Launch = ResolveExePath(value), Source = "path" });
        }
        return result.DistinctBy(item => item.Key).ToList();
    }

    private Button BuildAppButton(AppEntry entry)
    {
        var processName = ProcessNameOf(entry);
        var running = IsRunning(processName);
        var foreground = running && !string.IsNullOrEmpty(processName)
            && _state.Context.Process.Equals(processName, StringComparison.OrdinalIgnoreCase);
        var accent = AccentBrush();
        var button = new Button
        {
            Width = 40,
            Height = 40,
            Margin = new Thickness(2, 0, 2, 8),
            VerticalAlignment = VerticalAlignment.Bottom,
            Background = foreground ? new SolidColorBrush(Color.FromArgb(40, ((SolidColorBrush)accent).Color.R, ((SolidColorBrush)accent).Color.G, ((SolidColorBrush)accent).Color.B)) : Brushes.Transparent,
            BorderBrush = foreground ? accent : Brushes.Transparent,
            BorderThickness = new Thickness(foreground ? 1 : 0),
            Cursor = Cursors.Hand,
            ToolTip = $"{entry.Name}{(running ? " · abierta" : " · sin abrir")}",
            Content = BuildIcon(entry, running)
        };
        button.Click += (_, _) => ActivateOrLaunch(entry, processName);
        button.MouseRightButtonUp += (_, _) => ShowAppWindows(entry, processName);
        return button;
    }

    private UIElement BuildIcon(AppEntry entry, bool running)
    {
        var grid = new Grid();
        var icon = Index.ShellIcons.GetIcon(entry.IsUwp ? entry.Aumid : entry.Launch, 28);
        if (icon is null)
        {
            grid.Children.Add(new TextBlock
            {
                Text = string.IsNullOrEmpty(entry.Name) ? "?" : entry.Name[..1].ToUpperInvariant(),
                Foreground = ResourceBrush("VexaTextBrush", "#EEF0F4"),
                FontSize = 14,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
        }
        else
        {
            grid.Children.Add(new Image { Source = icon, Width = 24, Height = 24, Opacity = running ? 1 : 0.55 });
        }
        grid.Children.Add(new System.Windows.Shapes.Ellipse
        {
            Width = 4,
            Height = 4,
            Fill = running ? AccentBrush() : ResourceBrush("VexaMutedBrush", "#6C7482"),
            VerticalAlignment = VerticalAlignment.Bottom,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, -6)
        });
        return grid;
    }

    private void ActivateOrLaunch(AppEntry entry, string processName)
    {
        if (IsRunning(processName))
        {
            if (_state.Context.Process.Equals(processName, StringComparison.OrdinalIgnoreCase))
            {
                // Already active: minimize its windows.
                foreach (var (hwnd, _, proc) in Native.TopLevelWindows())
                    if (proc.Equals(processName, StringComparison.OrdinalIgnoreCase)) Native.ShowWindow(hwnd, Native.SwMinimize);
                return;
            }
            if (Native.TryActivateProcess(processName)) return;
        }
        try
        {
            if (entry.IsUwp && !string.IsNullOrEmpty(entry.Aumid))
                Process.Start(new ProcessStartInfo("explorer.exe", $"shell:AppsFolder\\{entry.Aumid}") { UseShellExecute = true });
            else
                Process.Start(new ProcessStartInfo(entry.Launch) { UseShellExecute = true });
        }
        catch { }
    }

    private void ShowAppWindows(AppEntry entry, string processName)
    {
        var windows = Native.TopLevelWindows().Where(item => item.Process.Equals(processName, StringComparison.OrdinalIgnoreCase)).ToList();
        if (windows.Count == 0) return;
        OpenPopup("Ventanas de " + entry.Name, panel =>
        {
            foreach (var (hwnd, title, _) in windows)
            {
                panel.Children.Add(ItemButton(title, () =>
                {
                    if (Native.IsIconic(hwnd)) Native.ShowWindow(hwnd, Native.SwRestore);
                    Native.SetForegroundWindow(hwnd);
                    ClosePopup();
                }));
            }
        });
    }

    private void ShowTrayPeek()
    {
        _host.ShowNativeTaskbar();
        _trayTimer.Stop();
        _trayTimer.Start();
    }

    private void ShowOtherWindows()
    {
        OpenPopup("Otras ventanas", panel =>
        {
            panel.Children.Add(new TextBlock { Text = "Cargando…", Foreground = ResourceBrush("VexaMutedBrush", "#6C7482") });
            _ = LoadOtherWindowsAsync(panel);
        });
    }

    private async Task LoadOtherWindowsAsync(StackPanel panel)
    {
        var windows = await _core.GetWindowsAsync();
        panel.Children.Clear();
        if (windows.Count == 0) panel.Children.Add(new TextBlock { Text = "Sin ventanas abiertas.", Foreground = ResourceBrush("VexaMutedBrush", "#6C7482") });
        foreach (var win in windows.OrderByDescending(item => item.IsForeground).ThenBy(item => item.Title))
        {
            panel.Children.Add(ItemButton($"{(win.IsForeground ? "● " : "")}{win.Title}", () =>
            {
                var hwnd = new IntPtr(win.Hwnd);
                if (Native.IsIconic(hwnd)) Native.ShowWindow(hwnd, Native.SwRestore);
                Native.SetForegroundWindow(hwnd);
                ClosePopup();
            }));
        }
    }

    private void ToggleCentralPanel()
    {
        if (_popup is not null) { ClosePopup(); return; }
        // The click that closes the panel (outside click) must not reopen it.
        if (Environment.TickCount64 - _panelClosedAt < 300) { _panelClosedAt = 0; return; }
        var panel = new StackPanel();
        var central = _state.Desk.Taskbar.Central;

        panel.Children.Add(SectionTitle("Red"));
        if (central.Wifi || central.Bluetooth)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            if (central.Wifi) row.Children.Add(RadioButton("Wi-Fi", RadioKind.WiFi));
            if (central.Bluetooth) row.Children.Add(RadioButton("Bluetooth", RadioKind.Bluetooth));
            panel.Children.Add(row);
            panel.Children.Add(new TextBlock
            {
                Text = "Wi-Fi y Bluetooth se controlan con la API de radios de Windows; si el sistema lo impide, se abren los ajustes.",
                Foreground = ResourceBrush("VexaMutedBrush", "#6C7482"),
                FontSize = 10,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6)
            });
        }

        if (central.Mixer)
        {
            panel.Children.Add(SectionTitle("Mezclador"));
            var volumeLabel = new TextBlock { Foreground = ResourceBrush("VexaText2Brush", "#A3ABBA"), FontSize = 11, Text = "Volumen general" };
            panel.Children.Add(volumeLabel);
            var slider = new Slider { Minimum = 0, Maximum = 100, Value = _state.MasterVolume > 0 ? _state.MasterVolume : 50, Margin = new Thickness(0, 2, 0, 4) };
            slider.ValueChanged += (_, _) =>
            {
                if (slider.IsMouseCaptureWithin) _ = _core.SendAsync("audio.set", new { cmd = "master.volume", value = slider.Value });
            };
            panel.Children.Add(slider);
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            row.Children.Add(ItemButton("Silenciar", () => _ = _core.SendAsync("audio.set", new { cmd = "master.mute" })));
            row.Children.Add(ItemButton("Cambiar salida", () => _ = _core.SendAsync("audio.set", new { cmd = "device.cycle" })));
            panel.Children.Add(row);
            foreach (var session in _state.AudioSessions.Take(4))
            {
                var line = new DockPanel { Margin = new Thickness(0, 1, 0, 1) };
                var mute = new Button { Content = session.Muted ? "🔇" : "🔊", Width = 28, Background = Brushes.Transparent, Foreground = ResourceBrush("VexaTextBrush", "#EEF0F4"), BorderThickness = new Thickness(0), Cursor = Cursors.Hand };
                mute.Click += (_, _) => _ = _core.SendAsync("audio.set", new { cmd = "app.mute", process = session.Process, muted = !session.Muted });
                DockPanel.SetDock(mute, Dock.Left);
                line.Children.Add(mute);
                var name = new TextBlock { Text = session.Process, Width = 100, Foreground = ResourceBrush("VexaText2Brush", "#A3ABBA"), FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
                DockPanel.SetDock(name, Dock.Left);
                line.Children.Add(name);
                var appSlider = new Slider { Minimum = 0, Maximum = 100, Value = session.Volume, SmallChange = 5 };
                appSlider.ValueChanged += (_, _) =>
                {
                    if (appSlider.IsMouseCaptureWithin) _ = _core.SendAsync("audio.set", new { cmd = "app.volume", process = session.Process, value = appSlider.Value });
                };
                line.Children.Add(appSlider);
                panel.Children.Add(line);
            }
        }

        panel.Children.Add(SectionTitle("Resumen"));
        panel.Children.Add(new TextBlock { Text = DateTime.Now.ToString("dddd dd/MM · HH:mm"), Foreground = ResourceBrush("VexaTextBrush", "#EEF0F4"), FontSize = 12 });
        panel.Children.Add(new TextBlock { Text = $"Red: {(NetworkInterface.GetIsNetworkAvailable() ? "conectada" : "sin conexión")} · Batería: {(BatteryPercent() is { } b ? b + "%" : "sin batería")}", Foreground = ResourceBrush("VexaText2Brush", "#A3ABBA"), FontSize = 11, Margin = new Thickness(0, 2, 0, 0) });

        OpenPopup("Panel", p => p.Children.Add(panel), 240);
    }

    private void OpenPopup(string title, Action<StackPanel> build, double width = 260)
    {
        ClosePopup();
        var panel = new StackPanel();
        panel.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, Foreground = ResourceBrush("VexaTextBrush", "#EEF0F4"), FontSize = 13, Margin = new Thickness(0, 0, 0, 6) });
        build(panel);
        var popup = new Window
        {
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            ShowInTaskbar = false,
            Topmost = true,
            ShowActivated = true,
            ResizeMode = ResizeMode.NoResize,
            SizeToContent = SizeToContent.Height,
            Width = width,
            Content = new Border
            {
                Background = ResourceBrush("VexaSurface2Brush", "#1C1F26"),
                BorderBrush = ResourceBrush("VexaHairlineBrush", "#2C313B"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(20),
                Padding = new Thickness(12),
                Child = new ScrollViewer { MaxHeight = 420, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = panel }
            }
        };
        // The popup takes focus, so Deactivated fires on any outside click.
        popup.Deactivated += (_, _) => { if (ReferenceEquals(_popup, popup)) ClosePopup(); };
        Native.MakeToolWindow(popup, noActivate: false, topmost: true);
        _popup = popup;
        _popupTitle = title;
        _panelClosedAt = 0;
        popup.Left = Math.Clamp(Left + Width / 2 - width / 2, Native.PrimaryBounds().Left + 8, Native.PrimaryBounds().Right - width - 8);
        popup.Loaded += (_, _) => popup.Top = Top - popup.ActualHeight - 8;
        popup.Show();
        popup.Activate();
    }

    private void ClosePopup()
    {
        if (_popup is null) return;
        var wasPanel = _popupTitle == "Panel";
        var popup = _popup;
        _popup = null;
        _popupTitle = null;
        if (wasPanel) _panelClosedAt = Environment.TickCount64;
        try { popup.Close(); } catch { }
    }

    private void UpdateClock()
    {
        if (_state.Desk.Taskbar.ShowClock)
        {
            _clockText.Text = DateTime.Now.ToString("HH:mm  dd/MM");
            _clockText.Visibility = Visibility.Visible;
        }
        else _clockText.Visibility = Visibility.Collapsed;
    }

    private Button RadioButton(string prefix, RadioKind kind)
    {
        var button = ItemButton($"{prefix}: …", () => { });
        button.Tag = (kind, prefix);
        button.Click += async (_, _) => await ToggleRadioAsync(button);
        button.Loaded += async (_, _) => await RefreshRadioAsync(button);
        return button;
    }

    private static (RadioKind Kind, string Prefix) RadioMeta(Button button) =>
        button.Tag is ValueTuple<RadioKind, string> meta ? meta : (RadioKind.WiFi, "");

    private static async Task RefreshRadioAsync(Button button)
    {
        var (kind, prefix) = RadioMeta(button);
        var status = await RadioService.GetAsync(kind);
        if (status.Available)
        {
            button.Content = $"{prefix}: {(status.On ? "encendido" : "apagado")}";
            button.ToolTip = $"{status.Name} · clic para {(status.On ? "apagar" : "encender")}";
        }
        else
        {
            button.Content = $"{prefix}: no disponible";
            button.ToolTip = "Abrir los ajustes de Windows";
        }
    }

    private async Task ToggleRadioAsync(Button button)
    {
        var (kind, _) = RadioMeta(button);
        var status = await RadioService.GetAsync(kind);
        if (!status.Available || !await RadioService.SetAsync(kind, !status.On))
        {
            // Windows can deny radio changes (managed device or airplane mode): fall back to settings.
            OpenRadioSettings(kind);
            return;
        }
        await RefreshRadioAsync(button);
    }

    private static void OpenRadioSettings(RadioKind kind) =>
        OpenSettings(kind == RadioKind.WiFi ? "ms-settings:network-wifi" : "ms-settings:bluetooth");

    private static void OpenSettings(string uri)
    {
        try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); } catch { }
    }

    private static string ResolveExePath(string value)
    {
        try
        {
            if (value.Contains(System.IO.Path.DirectorySeparatorChar) || value.Contains('/')) return value;
            foreach (var directory in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(System.IO.Path.PathSeparator))
            {
                if (string.IsNullOrWhiteSpace(directory)) continue;
                var candidate = System.IO.Path.Combine(directory.Trim(), value);
                if (System.IO.File.Exists(candidate)) return candidate;
            }
            var system = System.IO.Path.Combine(Environment.SystemDirectory, value);
            if (System.IO.File.Exists(system)) return system;
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey($@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\{value}")
                ?? Microsoft.Win32.Registry.CurrentUser.OpenSubKey($@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\{value}");
            if (key?.GetValue(null) is string registered && System.IO.File.Exists(registered.Trim('"'))) return registered.Trim('"');
        }
        catch { }
        return value;
    }

    private static string ProcessNameOf(AppEntry entry)
    {
        try
        {
            if (entry.IsUwp) return "";
            if (entry.Launch.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
            {
                var shellType = Type.GetTypeFromProgID("WScript.Shell");
                var shell = shellType is null ? null : Activator.CreateInstance(shellType);
                if (shell is null) return "";
                var shortcut = shellType!.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, [entry.Launch]);
                var target = Convert.ToString(shortcut?.GetType().InvokeMember("TargetPath", System.Reflection.BindingFlags.GetProperty, null, shortcut, null)) ?? "";
                return System.IO.Path.GetFileName(target).ToLowerInvariant();
            }
            return System.IO.Path.GetFileName(entry.Launch).ToLowerInvariant();
        }
        catch { return ""; }
    }

    private static bool IsRunning(string processName)
    {
        if (string.IsNullOrEmpty(processName)) return false;
        try
        {
            var name = System.IO.Path.GetFileNameWithoutExtension(processName);
            var list = Process.GetProcessesByName(name);
            foreach (var process in list) process.Dispose();
            return list.Length > 0;
        }
        catch { return false; }
    }

    private Button TaskbarButton(string label, string tip, Action action, double width = 44, double height = 40)
    {
        var button = new Button
        {
            Content = label,
            Width = width,
            Height = height,
            Margin = new Thickness(2, 0, 2, 8),
            VerticalAlignment = VerticalAlignment.Bottom,
            Background = Brushes.Transparent,
            Foreground = ResourceBrush("VexaText2Brush", "#A3ABBA"),
            FontSize = 10,
            BorderThickness = new Thickness(0),
            Cursor = Cursors.Hand,
            ToolTip = tip
        };
        button.Click += (_, _) => action();
        return button;
    }

    private Button ItemButton(string label, Action action)
    {
        var button = new Button
        {
            Content = label,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            Background = ResourceBrush("VexaSurface3Brush", "#252932"),
            Foreground = ResourceBrush("VexaTextBrush", "#EEF0F4"),
            BorderBrush = ResourceBrush("VexaHairlineBrush", "#2C313B"),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(8, 4, 8, 4),
            Margin = new Thickness(0, 0, 4, 4),
            FontSize = 11,
            Cursor = Cursors.Hand
        };
        button.Click += (_, _) => action();
        return button;
    }

    private TextBlock SectionTitle(string text) => new()
    {
        Text = text.ToUpperInvariant(),
        FontFamily = new FontFamily("Geist Mono, Consolas"),
        FontSize = 9,
        Foreground = ResourceBrush("VexaMutedBrush", "#6C7482"),
        Margin = new Thickness(0, 4, 0, 3)
    };

    private Brush AccentBrush()
    {
        try
        {
            var color = (Color)ColorConverter.ConvertFromString(_state.Context.Accent ?? "#FF7A3D");
            return new SolidColorBrush(color);
        }
        catch { return ResourceBrush("VexaAccentBrush", "#FF7A3D"); }
    }

    private Brush ResourceBrush(string key, string fallback) =>
        TryFindResource(key) as Brush ?? (Brush)new BrushConverter().ConvertFromString(fallback)!;

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemPowerStatus
    {
        public byte AcLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte SystemStatusFlag;
        public int BatteryLifeTime;
        public int BatteryFullLifeTime;
    }

    [DllImport("kernel32.dll")]
    private static extern bool GetSystemPowerStatus(out SystemPowerStatus status);

    private static int? BatteryPercent()
    {
        try
        {
            if (GetSystemPowerStatus(out var status) && status.BatteryLifePercent <= 100 && (status.BatteryFlag & 128) == 0)
                return status.BatteryLifePercent;
        }
        catch { }
        return null;
    }
}
