using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using VexaDesk.Input;

namespace VexaDesk.Island;

/// <summary>
/// Dynamic island on the primary monitor: 144×36 pill collapsed, 340×210
/// expanded. Expands on hover (120 ms) and on events for 4 s. Never takes focus.
/// </summary>
public sealed class IslandWindow : Window
{
    private readonly DeskState _state;
    private readonly CoreClient _core;
    private readonly IslandBannerQueue _queue = new();
    private readonly PomodoroTimer _pomodoro;
    private readonly AgentIdleDetector _detector = new();
    private readonly DispatcherTimer _hoverTimer = new() { Interval = TimeSpan.FromMilliseconds(120) };
    private readonly DispatcherTimer _tick = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer _collapseTimer = new();
    private readonly DispatcherTimer _fullscreenTimer = new() { Interval = TimeSpan.FromMilliseconds(600) };
    private readonly Dictionary<string, TimeSpan> _lastCpu = new();
    private DateTimeOffset _lastCpuAt = DateTimeOffset.UtcNow;
    private bool _expanded;
    private bool _mouseOver;
    private bool _hiddenForFullscreen;
    private DateOnly? _calendarNoticeDate;
    private string? _bannerText;
    private bool _bannerCritical;
    private string? _bannerAgentStatus;
    private bool _bannerEstimated;
    private CalendarEventInfo? _nextEvent;

    public IslandWindow(DeskState state, CoreClient core)
    {
        _state = state;
        _core = core;
        _pomodoro = new PomodoroTimer(state.Desk.Pomodoro);
        Title = "VexaDesk Island";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        ShowActivated = false;
        Focusable = false;
        Width = 144;
        Height = 36;

        _hoverTimer.Tick += (_, _) =>
        {
            _hoverTimer.Stop();
            if (_mouseOver) Expand(auto: false, duration: null);
        };
        _tick.Tick += (_, _) => OnSecond();
        _fullscreenTimer.Tick += (_, _) => UpdateFullscreenVisibility();
        _collapseTimer.Tick += (_, _) =>
        {
            _collapseTimer.Stop();
            if (!_mouseOver) Collapse();
        };
        MouseEnter += (_, _) => { _mouseOver = true; _hoverTimer.Start(); };
        MouseLeave += (_, _) => { _mouseOver = false; _hoverTimer.Stop(); if (!_bannerCritical) Collapse(); };

        _state.MediaChanged += () => Dispatcher.BeginInvoke(() => RefreshIfExpanded());
        _state.AgentEvent += evt => Dispatcher.BeginInvoke(() => OnAgentEvent(evt));
        _state.Alert += alert => Dispatcher.BeginInvoke(() => OnAlert(alert));
        _state.CalendarChanged += () => Dispatcher.BeginInvoke(OnCalendarChanged);
        _state.DeskChanged += () => Dispatcher.BeginInvoke(() => { _pomodoro.Configure(_state.Desk.Pomodoro); RefreshIfExpanded(); });
        _state.ContextChanged += () => Dispatcher.BeginInvoke(RefreshIfExpanded);

        Show();
        MoveToAnchor();
        Collapse();
        RenderContent();

        _tick.Start();
        _fullscreenTimer.Start();
        // Lets the window receive the emergency hotkey message if registered on it.
        SourceInitialized += (_, _) =>
        {
            Native.MakeToolWindow(this, noActivate: true, topmost: true);
            Native.ApplyPillRegion(this, 144, 36, 36);
        };
    }

    private void MoveToAnchor()
    {
        var bounds = Native.PrimaryBounds();
        var area = Native.PrimaryWorkArea();
        var top = Math.Max(area.Top, bounds.Top) + 8;
        Left = bounds.Left + (bounds.Width - Width) / 2;
        Top = top;
    }

    private void Expand(bool auto, TimeSpan? duration)
    {
        if (_hiddenForFullscreen) return;
        if (!_expanded)
        {
            _expanded = true;
            Width = 340;
            Height = 210;
            MoveToAnchor();
            Native.ApplyPillRegion(this, 340, 210, 28);
            RenderContent();
        }
        _collapseTimer.Stop();
        if (auto && duration is not null)
        {
            _collapseTimer.Interval = duration.Value;
            _collapseTimer.Start();
        }
    }

    private void Collapse()
    {
        if (_bannerCritical && !_mouseOver) return;
        _expanded = false;
        Width = 144;
        Height = 36;
        MoveToAnchor();
        Native.ApplyPillRegion(this, 144, 36, 36);
        RenderContent();
    }

    private void RefreshIfExpanded()
    {
        if (_expanded) RenderContent();
    }

    private void OnSecond()
    {
        if (_pomodoro.Running)
        {
            var ended = _pomodoro.Tick();
            if (ended is not null)
            {
                ShowBanner(BannerKind.PomodoroPhase, $"Terminó: {ended} · ahora {_pomodoro.PhaseName}", "Temporizador", "done");
                _ = _core.SendAsync("pomodoro.phase", new { phase = _pomodoro.PhaseName, completed = _pomodoro.CompletedFocus });
            }
        }
        CheckAgents();
        CheckUpcomingEvent();
        if (_expanded) RenderContent();
        else RenderCollapsedMedia();
    }

    private void CheckAgents()
    {
        if (!_state.Desk.Island.Modules.Agents || !_state.Desk.Agents.FallbackDetection) return;
        var now = DateTimeOffset.UtcNow;
        if ((now - _lastCpuAt).TotalSeconds < 2) return;
        foreach (var known in _state.Desk.Agents.Known ?? [])
        {
            foreach (var processName in known.Processes ?? [])
            {
                var processes = Process.GetProcessesByName(System.IO.Path.GetFileNameWithoutExtension(processName));
                if (processes.Length == 0) { _detector.Evaluate(known.Id, false, 0, now, _state.Desk.Agents.IdleSeconds); continue; }
                double cpu = 0;
                foreach (var process in processes)
                {
                    try
                    {
                        var total = process.TotalProcessorTime;
                        if (_lastCpu.TryGetValue(processName, out var last))
                        {
                            var seconds = Math.Max(0.2, (now - _lastCpuAt).TotalSeconds);
                            cpu = Math.Max(cpu, (total - last).TotalSeconds / seconds / Environment.ProcessorCount * 100.0);
                        }
                        _lastCpu[processName] = total;
                    }
                    catch { }
                    finally { process.Dispose(); }
                }
                if (_detector.Evaluate(known.Id, true, cpu, now, _state.Desk.Agents.IdleSeconds))
                {
                    var evt = new AgentEventInfo
                    {
                        Tool = known.Id, Status = "done", Title = $"{known.Name}: sin actividad",
                        Message = "Estimado por CPU (no es un aviso explícito)", Estimated = true, At = now
                    };
                    OnAgentEvent(evt);
                }
            }
        }
        _lastCpuAt = now;
    }

    private void CheckUpcomingEvent()
    {
        if (!_state.Desk.Island.Modules.Calendar) return;
        var next = _state.Calendar.Events.Where(e => e.Start > DateTimeOffset.UtcNow.AddMinutes(-1)).OrderBy(e => e.Start).FirstOrDefault();
        _nextEvent = next;
        if (next is null) return;
        var minutes = (next.Start - DateTimeOffset.UtcNow).TotalMinutes;
        if (minutes is >= 0 and <= 10 && _calendarNoticeDate != DateOnly.FromDateTime(DateTime.Now))
        {
            _calendarNoticeDate = DateOnly.FromDateTime(DateTime.Now);
            ShowBanner(BannerKind.CalendarEvent, $"Próximo: {next.Title} a las {next.Start.ToLocalTime():HH:mm}", "Calendario", "info");
        }
    }

    private void OnCalendarChanged()
    {
        RefreshIfExpanded();
    }

    private void OnAgentEvent(AgentEventInfo evt)
    {
        var kind = evt.Status == "error" ? BannerKind.AgentError : BannerKind.AgentDone;
        var prefix = evt.Estimated ? "[estimado] " : "";
        var text = $"{prefix}{evt.Tool}: {evt.Title}{(string.IsNullOrWhiteSpace(evt.Message) ? "" : " — " + evt.Message)}";
        ShowBanner(kind, text, evt.Tool, evt.Status, evt.Estimated);
    }

    private void OnAlert(AlertInfo alert)
    {
        var kind = alert.Severity == "critical" ? BannerKind.CriticalAlert : BannerKind.AgentError;
        ShowBanner(kind, alert.Text, "Sistema", alert.Severity == "critical" ? "error" : "info", persistent: alert.Severity == "critical");
    }

    private void ShowBanner(BannerKind kind, string text, string? tool, string? status, bool estimated = false, bool persistent = false)
    {
        _queue.Enqueue(new IslandBanner(Guid.NewGuid(), kind, text, persistent, tool, status, estimated));
        var banner = _queue.Next();
        if (banner is null) return;
        _bannerText = banner.Text;
        _bannerCritical = banner.Persistent || banner.Kind == BannerKind.CriticalAlert;
        _bannerAgentStatus = banner.Status;
        _bannerEstimated = banner.Estimated;
        if (_state.Desk.Island.HideInFullscreen && Native.IsFullscreenApp() && !_bannerCritical) return;
        Expand(auto: true, duration: _bannerCritical ? null : TimeSpan.FromSeconds(4));
        RenderContent();
    }

    private void DismissBanner()
    {
        _queue.CompleteCurrent(force: _bannerCritical);
        _bannerCritical = false;
        var next = _queue.Current;
        _bannerText = next?.Text;
        _bannerAgentStatus = next?.Status;
        _bannerEstimated = next?.Estimated ?? false;
        if (next is null && !_mouseOver) Collapse();
        RenderContent();
    }

    private void UpdateFullscreenVisibility()
    {
        var hide = _state.Desk.Island.HideInFullscreen && Native.IsFullscreenApp() && !_bannerCritical;
        if (hide && !_hiddenForFullscreen)
        {
            _hiddenForFullscreen = true;
            Hide();
        }
        else if (!hide && _hiddenForFullscreen)
        {
            _hiddenForFullscreen = false;
            Show();
            Native.MakeToolWindow(this, noActivate: true, topmost: true);
        }
    }

    private Brush ResourceBrush(string key, string fallback) =>
        TryFindResource(key) as Brush ?? (Brush)new BrushConverter().ConvertFromString(fallback)!;

    private Brush Accent()
    {
        try
        {
            var color = (Color)ColorConverter.ConvertFromString(_state.Context.Accent ?? "#FF7A3D");
            return new SolidColorBrush(color);
        }
        catch { return ResourceBrush("VexaAccentBrush", "#FF7A3D"); }
    }

    private Border Pill(string text, Brush? foreground = null, double fontSize = 13)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        var dot = new System.Windows.Shapes.Ellipse { Width = 8, Height = 8, Fill = Accent(), Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        panel.Children.Add(dot);
        panel.Children.Add(new TextBlock
        {
            Text = text,
            Foreground = foreground ?? ResourceBrush("VexaTextBrush", "#EEF0F4"),
            FontFamily = new FontFamily("Geist, Segoe UI"),
            FontSize = fontSize,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
            MaxWidth = 250
        });
        return new Border
        {
            Background = ResourceBrush("VexaSurface1Brush", "#14161B"),
            BorderBrush = ResourceBrush("VexaHairlineBrush", "#2C313B"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(36),
            Padding = new Thickness(14, 6, 14, 6),
            Child = panel
        };
    }

    private void RenderCollapsedMedia()
    {
        if (_expanded) return;
        var media = _state.Media;
        var text = media.IsPlaying && !string.IsNullOrWhiteSpace(media.Title) && _state.Desk.Island.Modules.Media
            ? (media.Title.Length > 24 ? media.Title[..24] + "…" : media.Title)
            : _state.CoreConnected ? "Vexa" : "Sin Core";
        Content = Pill(text);
    }

    private void RenderContent()
    {
        if (!_expanded)
        {
            RenderCollapsedMedia();
            return;
        }
        var root = new Border
        {
            Background = ResourceBrush("VexaSurface1Brush", "#14161B"),
            BorderBrush = ResourceBrush("VexaHairlineBrush", "#2C313B"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(28),
            Padding = new Thickness(14, 10, 14, 10),
            Child = BuildExpandedBody()
        };
        Content = root;
    }

    private UIElement BuildExpandedBody()
    {
        var stack = new StackPanel();
        if (!_state.CoreConnected)
        {
            stack.Children.Add(new TextBlock { Text = "Core no disponible", Foreground = ResourceBrush("VexaWarnBrush", "#FFC247"), FontSize = 12, Margin = new Thickness(0, 0, 0, 6) });
        }
        if (!string.IsNullOrEmpty(_bannerText))
        {
            var banner = new Border
            {
                CornerRadius = new CornerRadius(20),
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 0, 0, 6),
                Background = ResourceBrush("VexaSurface2Brush", "#1C1F26"),
                BorderBrush = _bannerAgentStatus == "error" ? ResourceBrush("VexaDangerBrush", "#FF4D5E") : ResourceBrush("VexaHairlineBrush", "#2C313B"),
                BorderThickness = new Thickness(1)
            };
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var text = new TextBlock
            {
                Text = _bannerText,
                TextWrapping = TextWrapping.Wrap,
                FontSize = 12,
                MaxHeight = 52,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Foreground = ResourceBrush("VexaTextBrush", "#EEF0F4")
            };
            grid.Children.Add(text);
            var label = _bannerCritical ? "Entendido" : "Cerrar";
            var button = SmallButton(label, DismissBanner);
            Grid.SetColumn(button, 1);
            grid.Children.Add(button);
            banner.Child = grid;
            stack.Children.Add(banner);
        }

        var order = _state.Desk.Island.Order ?? ["media", "agents", "pomodoro", "calendar", "alerts"];
        foreach (var key in order)
        {
            if (!_state.Desk.Island.Modules.Get(key)) continue;
            var section = key switch
            {
                "media" => BuildMedia(),
                "agents" => BuildAgents(),
                "pomodoro" => BuildPomodoro(),
                "calendar" => BuildCalendar(),
                "alerts" => BuildAlerts(),
                _ => null
            };
            if (section is not null) stack.Children.Add(section);
        }
        return new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = stack };
    }

    private UIElement? BuildMedia()
    {
        var media = _state.Media;
        if (string.IsNullOrWhiteSpace(media.Title)) return null;
        var panel = Section("Reproduciendo");
        panel.Children.Add(Text($"{(string.IsNullOrWhiteSpace(media.Artist) ? media.Title : $"{media.Title} — {media.Artist}")}{(media.IsPlaying ? "" : " (en pausa)")}", 12, "VexaText"));
        var controls = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
        controls.Children.Add(SmallButton("⏮", () => _ = _core.SendAsync("media.cmd", new { cmd = "prev" })));
        controls.Children.Add(SmallButton(media.IsPlaying ? "⏸" : "▶", () => _ = _core.SendAsync("media.cmd", new { cmd = "playpause" })));
        controls.Children.Add(SmallButton("⏭", () => _ = _core.SendAsync("media.cmd", new { cmd = "next" })));
        panel.Children.Add(controls);
        return panel;
    }

    private UIElement BuildAgents()
    {
        var panel = Section("Agentes de IA");
        var events = _state.AgentEvents.Take(3).ToList();
        if (events.Count == 0)
        {
            panel.Children.Add(Text("Sin avisos recientes.", 11, "VexaMuted"));
        }
        else
        {
            foreach (var evt in events)
            {
                var color = evt.Status == "error" ? "VexaDanger" : evt.Status == "done" ? "VexaOk" : "VexaText2";
                panel.Children.Add(Text($"{(evt.Estimated ? "[estimado] " : "")}{evt.Tool} · {evt.Status}: {evt.Title}", 11, color));
            }
        }
        return panel;
    }

    private UIElement BuildPomodoro()
    {
        var panel = Section("Pomodoro");
        var minutes = _pomodoro.RemainingSeconds / 60;
        var seconds = _pomodoro.RemainingSeconds % 60;
        panel.Children.Add(Text($"{_pomodoro.PhaseName} · {minutes:00}:{seconds:00}", 13, "VexaText"));
        var controls = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
        controls.Children.Add(SmallButton(_pomodoro.Running ? "Pausar" : "Iniciar", () =>
        {
            if (_pomodoro.Running) _pomodoro.Pause(); else _pomodoro.Start();
            RenderContent();
        }));
        controls.Children.Add(SmallButton("Saltar", () => { _pomodoro.Skip(); _ = _core.SendAsync("pomodoro.skip", new { }); RenderContent(); }));
        controls.Children.Add(SmallButton("Reiniciar", () => { _pomodoro.Reset(); RenderContent(); }));
        panel.Children.Add(controls);
        return panel;
    }

    private UIElement BuildCalendar()
    {
        var panel = Section("Calendario");
        var calendar = _state.Calendar;
        if (calendar.State == "reauth")
        {
            panel.Children.Add(Text("La sesión de Google venció.", 11, "VexaDanger"));
            panel.Children.Add(SmallButton("Reconectar", () => Process.Start(new ProcessStartInfo("http://127.0.0.1:47802/studio/") { UseShellExecute = true })));
            return panel;
        }
        if (calendar.State == "no_client")
        {
            panel.Children.Add(Text("Falta el Client ID. Configuralo en Studio → VexaDesk.", 11, "VexaWarn"));
            return panel;
        }
        if (!calendar.Connected && calendar.State != "connected")
        {
            panel.Children.Add(Text("Sin conexión con Google Calendar.", 11, "VexaMuted"));
            return panel;
        }
        var events = calendar.Events.Take(3).ToList();
        if (events.Count == 0) panel.Children.Add(Text("Sin eventos próximos.", 11, "VexaMuted"));
        foreach (var evt in events)
            panel.Children.Add(Text($"{evt.Start.ToLocalTime():dd/MM HH:mm} · {evt.Title}", 11, "VexaText2"));

        var title = new TextBox { Width = 150, Margin = new Thickness(0, 4, 4, 0), FontSize = 11 };
        var time = new TextBox { Width = 70, Margin = new Thickness(0, 4, 4, 0), FontSize = 11, Text = DateTime.Now.AddHours(1).ToString("yyyy-MM-dd HH:mm") };
        var addRow = new StackPanel { Orientation = Orientation.Horizontal };
        addRow.Children.Add(title);
        addRow.Children.Add(time);
        addRow.Children.Add(SmallButton("Agregar", () =>
        {
            if (string.IsNullOrWhiteSpace(title.Text)) return;
            _ = _core.SendAsync("calendar.add", new { title = title.Text.Trim(), start = time.Text.Trim(), durationMin = 60 });
            title.Text = "";
        }));
        panel.Children.Add(addRow);
        return panel;
    }

    private UIElement BuildAlerts()
    {
        var panel = Section("Alertas");
        if (_bannerCritical && !string.IsNullOrEmpty(_bannerText)) panel.Children.Add(Text(_bannerText, 11, "VexaDanger"));
        else panel.Children.Add(Text("Sin alertas críticas.", 11, "VexaMuted"));
        return panel;
    }

    private StackPanel Section(string title)
    {
        var panel = new StackPanel { Margin = new Thickness(0, 0, 0, 5) };
        panel.Children.Add(new TextBlock
        {
            Text = title.ToUpperInvariant(),
            FontFamily = new FontFamily("Geist Mono, Consolas"),
            FontSize = 9,
            Foreground = ResourceBrush("VexaMutedBrush", "#6C7482"),
            Margin = new Thickness(0, 0, 0, 2)
        });
        return panel;
    }

    private TextBlock Text(string text, double size, string brushKey) => new()
    {
        Text = text,
        FontFamily = new FontFamily("Geist, Segoe UI"),
        FontSize = size,
        Foreground = ResourceBrush(brushKey + "Brush", brushKey switch
        {
            "VexaDanger" => "#FF4D5E",
            "VexaOk" => "#3DDBC4",
            "VexaWarn" => "#FFC247",
            "VexaText2" => "#A3ABBA",
            "VexaMuted" => "#6C7482",
            _ => "#EEF0F4"
        }),
        TextTrimming = TextTrimming.CharacterEllipsis
    };

    private Button SmallButton(string label, Action action)
    {
        var button = new Button
        {
            Content = label,
            FontFamily = new FontFamily("Geist, Segoe UI"),
            FontSize = 11,
            Padding = new Thickness(8, 2, 8, 2),
            Margin = new Thickness(0, 0, 4, 0),
            Background = ResourceBrush("VexaSurface3Brush", "#252932"),
            Foreground = ResourceBrush("VexaTextBrush", "#EEF0F4"),
            BorderBrush = ResourceBrush("VexaHairlineBrush", "#2C313B"),
            BorderThickness = new Thickness(1),
            Cursor = Cursors.Hand
        };
        button.Click += (_, e) => { action(); e.Handled = true; };
        return button;
    }
}
