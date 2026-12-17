using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace VexaDesk.Input;

public static class HotkeyParser
{
    public const uint ModAlt = 0x1;
    public const uint ModControl = 0x2;
    public const uint ModShift = 0x4;
    public const uint ModWin = 0x8;

    public static bool TryParse(string? text, out uint modifiers, out uint virtualKey)
    {
        modifiers = 0;
        virtualKey = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var parts = text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 2) return false;
        foreach (var raw in parts)
        {
            var part = raw.ToLowerInvariant();
            switch (part)
            {
                case "ctrl" or "control": modifiers |= ModControl; break;
                case "alt": modifiers |= ModAlt; break;
                case "shift": modifiers |= ModShift; break;
                case "win" or "windows": modifiers |= ModWin; break;
                case "space": virtualKey = 0x20; break;
                case "enter": virtualKey = 0x0D; break;
                case "esc" or "escape": virtualKey = 0x1B; break;
                case "tab": virtualKey = 0x09; break;
                default:
                    if (part.Length == 1 && char.IsLetterOrDigit(part[0]))
                    {
                        virtualKey = char.ToUpperInvariant(part[0]);
                    }
                    else if (part.StartsWith('f') && int.TryParse(part[1..], out var fn) && fn is >= 1 and <= 24)
                    {
                        virtualKey = (uint)(0x70 + fn - 1);
                    }
                    else return false;
                    break;
            }
        }
        return virtualKey != 0 && modifiers != 0;
    }
}

/// <summary>Global hotkey registered on the window's message loop (RegisterHotKey).</summary>
public sealed class GlobalHotkey : IDisposable
{
    private const int WmHotkey = 0x0312;
    private readonly IntPtr _hwnd;
    private readonly HwndSource _source;
    private readonly int _id;
    private readonly Action _callback;
    private bool _registered;

    public bool Registered => _registered;

    public GlobalHotkey(IntPtr hwnd, int id, uint modifiers, uint virtualKey, Action callback)
    {
        _hwnd = hwnd;
        _id = id;
        _callback = callback;
        _source = HwndSource.FromHwnd(hwnd) ?? throw new InvalidOperationException("Window is not ready for hotkeys.");
        _source.AddHook(WndProc);
        _registered = RegisterHotKey(hwnd, id, modifiers | 0x4000, virtualKey);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == _id)
        {
            _callback();
            handled = true;
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_registered) UnregisterHotKey(_hwnd, _id);
        _registered = false;
        _source.RemoveHook(WndProc);
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
