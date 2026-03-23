using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using VisibleMouseMacro.Core.Models;
using VisibleMouseMacro.Core.Services;

namespace VisibleMouseMacro.App.Services;

public sealed class GlobalHotkeyService : IHotkeyService, IDisposable
{
    private readonly HwndSource _source;
    private readonly Dictionary<Guid, int> _macroToHotkeyId = new();
    private readonly Dictionary<int, (Guid MacroId, PlayMode Mode)> _hotkeyMap = new();
    private int _nextHotkeyId = 1;

    public event Action<Guid, PlayMode>? HotkeyTriggered;

    public GlobalHotkeyService()
    {
        var parameters = new HwndSourceParameters("VisibleMouseMacroHotkeys")
        {
            Width = 0,
            Height = 0,
            PositionX = 0,
            PositionY = 0,
            WindowStyle = 0x800000
        };

        _source = new HwndSource(parameters);
        _source.AddHook(WndProc);
    }

    public void Register(Guid macroId, string gesture, PlayMode mode)
    {
        if (macroId == Guid.Empty)
        {
            throw new ArgumentException("Macro id must be set.", nameof(macroId));
        }

        if (string.IsNullOrWhiteSpace(gesture))
        {
            throw new ArgumentException("Hotkey gesture is required.", nameof(gesture));
        }

        Unregister(macroId);

        var parsed = ParseGesture(gesture);

        var hotkeyId = _nextHotkeyId++;
        if (!RegisterHotKey(_source.Handle, hotkeyId, parsed.Modifiers, parsed.VirtualKey))
        {
            var error = Marshal.GetLastWin32Error();
            var message = BuildRegisterErrorMessage(gesture, error);
            throw new InvalidOperationException(message, new Win32Exception(error));
        }

        _macroToHotkeyId[macroId] = hotkeyId;
        _hotkeyMap[hotkeyId] = (macroId, mode);
    }

    public void Unregister(Guid macroId)
    {
        if (!_macroToHotkeyId.TryGetValue(macroId, out var hotkeyId))
        {
            return;
        }

        UnregisterHotKey(_source.Handle, hotkeyId);
        _macroToHotkeyId.Remove(macroId);
        _hotkeyMap.Remove(hotkeyId);
    }

    public void Dispose()
    {
        foreach (var pair in _macroToHotkeyId)
        {
            UnregisterHotKey(_source.Handle, pair.Value);
        }

        _macroToHotkeyId.Clear();
        _hotkeyMap.Clear();

        _source.RemoveHook(WndProc);
        _source.Dispose();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int WmHotkey = 0x0312;
        if (msg != WmHotkey)
        {
            return IntPtr.Zero;
        }

        var hotkeyId = wParam.ToInt32();
        if (_hotkeyMap.TryGetValue(hotkeyId, out var binding))
        {
            HotkeyTriggered?.Invoke(binding.MacroId, binding.Mode);
            handled = true;
        }

        return IntPtr.Zero;
    }

    private static string BuildRegisterErrorMessage(string gesture, int error)
    {
        return error switch
        {
            1409 => $"Hotkey {gesture} is already in use by this app or another app.",
            87 => $"Hotkey {gesture} is invalid.",
            _ => $"Failed to register hotkey {gesture}. Win32 error: {error}."
        };
    }

    private static (uint Modifiers, uint VirtualKey) ParseGesture(string gesture)
    {
        const uint ModAlt = 0x0001;
        const uint ModControl = 0x0002;
        const uint ModShift = 0x0004;
        const uint ModWin = 0x0008;
        const uint ModNoRepeat = 0x4000;

        var parts = gesture.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 2)
        {
            throw new ArgumentException("Gesture should contain at least one modifier and one key.");
        }

        uint modifiers = ModNoRepeat;
        string keyToken = string.Empty;

        foreach (var token in parts)
        {
            var normalized = token.Trim().ToUpperInvariant();
            switch (normalized)
            {
                case "CTRL":
                case "CONTROL":
                    modifiers |= ModControl;
                    break;
                case "ALT":
                    modifiers |= ModAlt;
                    break;
                case "SHIFT":
                    modifiers |= ModShift;
                    break;
                case "WIN":
                case "WINDOWS":
                    modifiers |= ModWin;
                    break;
                default:
                    keyToken = normalized;
                    break;
            }
        }

        if (string.IsNullOrWhiteSpace(keyToken))
        {
            throw new ArgumentException("Gesture key part is missing.");
        }

        return (modifiers, ParseKey(keyToken));
    }

    private static uint ParseKey(string key)
    {
        if (key.Length == 1 && key[0] >= 'A' && key[0] <= 'Z')
        {
            return key[0];
        }

        if (key.Length == 1 && key[0] >= '0' && key[0] <= '9')
        {
            return key[0];
        }

        if (key.StartsWith("F", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(key[1..], out var functionIndex)
            && functionIndex is >= 1 and <= 24)
        {
            return (uint)(0x70 + functionIndex - 1);
        }

        return key switch
        {
            "SPACE" => 0x20,
            "ENTER" => 0x0D,
            "TAB" => 0x09,
            "ESC" or "ESCAPE" => 0x1B,
            "UP" => 0x26,
            "DOWN" => 0x28,
            "LEFT" => 0x25,
            "RIGHT" => 0x27,
            _ => throw new ArgumentException($"Unsupported hotkey key: {key}")
        };
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
