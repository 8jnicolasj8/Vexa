using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using VexaDesk.Index;

namespace VexaDesk.Launcher;

/// <summary>
/// Quick app launcher: 640×395 max, search box 56 px, rows 44 px.
/// Shows pinned favorites when empty, ranked results while typing.
/// </summary>
public sealed class LauncherWindow : Window
{
    private readonly DeskState _state;
    private readonly CoreClient _core;
    private readonly AppIndexer _index;
    private readonly TextBox _search;
    private readonly StackPanel _rows;
    private readonly List<AppEntry> _visible = [];
    private readonly List<string> _recentKeys = [];
    private int _selected;
    private bool _pinned = true;

    public LauncherWindow(DeskState state, CoreClient core, AppIndexer index)
    {
        _state = state;
        _core = core;
        _index = index;
        Title = "VexaDesk";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        Width = 640;
        Height = 132;
        MaxHeight = 395;

        var root = new Border
        {
            Background = Brush("VexaSurface1Brush", "#14161B"),
            BorderBrush = Brush("VexaHairlineBrush", "#2C313B"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(24),
            Padding = new Thickness(16, 16, 16, 12),
            Effect = null
        };
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(56) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var searchBox = new Border
        {
            Background = Brush("VexaSurface2Brush", "#1C1F26"),
            CornerRadius = new CornerRadius(20),
            Padding = new Thickness(16, 0, 16, 0),
            VerticalAlignment = VerticalAlignment.Stretch
        };
        _search = new TextBox
        {
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Foreground = Brush("VexaTextBrush", "#EEF0F4"),
            CaretBrush = Brush("VexaAccentBrush", "#FF7A3D"),
            FontFamily = new FontFamily("Geist, Segoe UI"),
            FontSize = 20,
            VerticalContentAlignment = VerticalAlignment.Center,
            IsTabStop = true
        };
        _search.TextChanged += (_, _) => Refresh();
        _search.PreviewKeyDown += OnPreviewKeyDown;
        searchBox.Child = _search;
        Grid.SetRow(searchBox, 0);
        grid.Children.Add(searchBox);

        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 8, 0, 0) };
        _rows = new StackPanel();
        scroll.Content = _rows;
        Grid.SetRow(scroll, 1);
        grid.Children.Add(scroll);

        var hint = new TextBlock
        {
            Text = "↑↓ navegar · Enter abrir · Ctrl+D fijar/quitar · Esc cerrar",
            Foreground = Brush("VexaMutedBrush", "#6C7482"),
            FontFamily = new FontFamily("Geist Mono, Consolas"),
            FontSize = 11,
            Margin = new Thickness(4, 6, 0, 0)
        };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(hint, 2);
        grid.Children.Add(hint);
        root.Child = grid;
        Content = root;

        Deactivated += (_, _) => Hide();
        _state.DeskChanged += () => Dispatcher.BeginInvoke(Refresh);
        _index.Changed += () => Dispatcher.BeginInvoke(Refresh);
    }

    public void Toggle()
    {
        if (IsVisible) { Hide(); return; }
        ShowLauncher();
    }

    public void ShowLauncher()
    {
        _search.Text = "";
        var area = Native.PrimaryWorkArea();
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + area.Height * 0.18;
        Opacity = 0;
        Show();
        Activate();
        Focus();
        _search.Focus();
        Refresh();
        var animation = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new SpringEasing()
        };
        BeginAnimation(OpacityProperty, animation);
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { Hide(); e.Handled = true; }
        else if (e.Key == Key.Down) { MoveSelection(1); e.Handled = true; }
        else if (e.Key == Key.Up) { MoveSelection(-1); e.Handled = true; }
        else if (e.Key == Key.Enter) { LaunchSelected(); e.Handled = true; }
        else if (e.Key == Key.D && Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) { ToggleFavorite(); e.Handled = true; }
    }

    private void MoveSelection(int delta)
    {
        if (_visible.Count == 0) return;
        _selected = Math.Clamp(_selected + delta, 0, _visible.Count - 1);
        RenderRows();
    }

    private void Refresh()
    {
        var query = _search.Text;
        var favorites = _state.Desk.Launcher.Favorites ?? [];
        var entries = BuildEntries(favorites);
        _pinned = string.IsNullOrWhiteSpace(query);
        _visible.Clear();
        if (_pinned)
        {
            foreach (var fav in favorites)
            {
                var match = entries.FirstOrDefault(item => item.Key.Equals(fav.Path, StringComparison.OrdinalIgnoreCase)
                    || item.Key.Equals(fav.Aumid, StringComparison.OrdinalIgnoreCase)
                    || item.Name.Equals(fav.Name, StringComparison.OrdinalIgnoreCase));
                _visible.Add(match ?? new AppEntry { Name = fav.Name, Launch = fav.Path, Aumid = fav.Aumid, Source = "favorite" });
            }
        }
        else
        {
            _visible.AddRange(FuzzyMatcher.Rank(entries, query, item => item.Name,
                item => favorites.Any(fav => fav.Path.Equals(item.Key, StringComparison.OrdinalIgnoreCase) || fav.Aumid.Equals(item.Key, StringComparison.OrdinalIgnoreCase) || fav.Name.Equals(item.Name, StringComparison.OrdinalIgnoreCase)),
                item => _recentKeys.IndexOf(item.Key) is >= 0 and var idx ? Math.Max(0, 10 - idx) : 0).Take(8));
        }
        _selected = 0;
        RenderRows();
    }

    private List<AppEntry> BuildEntries(List<DeskFavorite> favorites)
    {
        var entries = _index.Entries.ToList();
        foreach (var fav in favorites)
        {
            if (!entries.Any(item => item.Name.Equals(fav.Name, StringComparison.OrdinalIgnoreCase)
                                     || item.Launch.Equals(fav.Path, StringComparison.OrdinalIgnoreCase)))
            {
                entries.Add(new AppEntry { Name = fav.Name, Launch = fav.Path, Aumid = fav.Aumid });
            }
        }
        return entries;
    }

    private void RenderRows()
    {
        _rows.Children.Clear();
        if (_visible.Count == 0)
        {
            _rows.Children.Add(new TextBlock
            {
                Text = "Sin resultados",
                Foreground = Brush("VexaMutedBrush", "#6C7482"),
                Margin = new Thickness(12, 8, 12, 8)
            });
            RecomputeHeight();
            return;
        }
        for (var i = 0; i < _visible.Count; i++)
        {
            var entry = _visible[i];
            var active = i == _selected;
            var row = new Border
            {
                Height = 44,
                CornerRadius = new CornerRadius(20),
                Padding = new Thickness(10, 0, 10, 0),
                Margin = new Thickness(0, 1, 0, 1),
                Background = active ? AccentBrush() : Brushes.Transparent,
                Cursor = Cursors.Hand
            };
            var line = new Grid();
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var icon = new Image { Width = 22, Height = 22, VerticalAlignment = VerticalAlignment.Center, Source = ShellIcons.GetIcon(entry.IsUwp ? entry.Aumid : entry.Launch, 32) };
            Grid.SetColumn(icon, 0);
            line.Children.Add(icon);
            var name = new TextBlock
            {
                Text = entry.Name,
                Foreground = active ? Brush("VexaBgBrush", "#0B0C0F") : Brush("VexaTextBrush", "#EEF0F4"),
                FontFamily = new FontFamily("Geist, Segoe UI"),
                FontSize = 15,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetColumn(name, 1);
            line.Children.Add(name);
            var fav = _state.Desk.Launcher.Favorites?.Any(f => f.Name.Equals(entry.Name, StringComparison.OrdinalIgnoreCase)) ?? false;
            if (fav)
            {
                var badge = new TextBlock
                {
                    Text = "fijado",
                    Foreground = active ? Brush("VexaBgBrush", "#0B0C0F") : Brush("VexaAccentBrush", "#FF7A3D"),
                    FontFamily = new FontFamily("Geist Mono, Consolas"),
                    FontSize = 10,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(badge, 2);
                line.Children.Add(badge);
            }
            row.Child = line;
            var index = i;
            row.MouseLeftButtonUp += (_, _) => { _selected = index; LaunchSelected(); };
            _rows.Children.Add(row);
        }
        RecomputeHeight();
    }

    private void RecomputeHeight()
    {
        var rowsHeight = Math.Min(_visible.Count, 6) * 46;
        Height = Math.Min(395, 56 + 16 + 12 + rowsHeight + 26);
    }

    private void ToggleFavorite()
    {
        if (_selected < 0 || _selected >= _visible.Count) return;
        var entry = _visible[_selected];
        var favorites = _state.Desk.Launcher.Favorites ?? [];
        var exists = favorites.Any(f => f.Name.Equals(entry.Name, StringComparison.OrdinalIgnoreCase));
        _ = _core.SendAsync("favorite.toggle", new { path = entry.Launch, aumid = entry.Aumid ?? "", name = entry.Name, remove = exists });
    }

    private void LaunchSelected()
    {
        if (_selected < 0 || _selected >= _visible.Count) return;
        var entry = _visible[_selected];
        Hide();
        Launch(entry);
    }

    public void Launch(AppEntry entry)
    {
        try
        {
            var key = entry.Key;
            _recentKeys.Remove(key);
            _recentKeys.Insert(0, key);
            if (_recentKeys.Count > 12) _recentKeys.RemoveAt(_recentKeys.Count - 1);

            if (entry.IsUwp && !string.IsNullOrEmpty(entry.Aumid))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"shell:AppsFolder\\{entry.Aumid}") { UseShellExecute = true });
                return;
            }
            var path = entry.Launch;
            var processName = ResolveProcessName(path);
            if (!string.IsNullOrEmpty(processName) && Native.TryActivateProcess(processName)) return;
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch { }
    }

    private static string ResolveProcessName(string path)
    {
        try
        {
            if (!path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) return Path.GetFileName(path);
            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            var shell = shellType is null ? null : Activator.CreateInstance(shellType);
            if (shell is null) return "";
            var shortcut = shellType!.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, [path]);
            var target = Convert.ToString(shortcut?.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, shortcut, null)) ?? "";
            return Path.GetFileName(target);
        }
        catch { return ""; }
    }

    private static Brush Brush(string key, string fallback)
    {
        return Application.Current?.TryFindResource(key) as Brush ?? (Brush)new BrushConverter().ConvertFromString(fallback)!;
    }

    private static Brush AccentBrush() => Brush("VexaAccentBrush", "#FF7A3D");
}

/// <summary>Short spring-like easing for WPF animations (no linear motion).</summary>
public sealed class SpringEasing : EasingFunctionBase
{
    protected override Freezable CreateInstanceCore() => new SpringEasing();
    protected override double EaseInCore(double normalizedTime)
    {
        const double c = 1.4;
        return 1 - Math.Exp(-6 * normalizedTime) * Math.Cos(c * 6 * normalizedTime);
    }
}
