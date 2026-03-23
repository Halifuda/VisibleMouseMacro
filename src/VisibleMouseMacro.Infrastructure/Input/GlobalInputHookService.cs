using System.Diagnostics;
using System.Runtime.InteropServices;
using VisibleMouseMacro.Core.Services;

namespace VisibleMouseMacro.Infrastructure.Input;

public sealed class GlobalInputHookService : IInputHookService
{
    private const int WhMouseLl = 14;
    private const int WhKeyboardLl = 13;

    private const int WmLButtonDown = 0x0201;
    private const int WmKeyDown = 0x0100;
    private const int WmKeyUp = 0x0101;

    private const int VkR = 0x52;
    private const int VkEscape = 0x1B;

    private IntPtr _mouseHook = IntPtr.Zero;
    private IntPtr _keyboardHook = IntPtr.Zero;

    private HookProc? _mouseProc;
    private HookProc? _keyboardProc;

    private bool _rPressed;

    public event Action<int, int, bool>? MouseClicked;

    public event Action<bool>? RKeyStateChanged;

    public event Action? EmergencyStopRequested;

    public void Start()
    {
        if (_mouseHook != IntPtr.Zero || _keyboardHook != IntPtr.Zero)
        {
            return;
        }

        _mouseProc = MouseHookCallback;
        _keyboardProc = KeyboardHookCallback;

        using var currentProcess = Process.GetCurrentProcess();
        using var currentModule = currentProcess.MainModule;
        var moduleName = currentModule?.ModuleName;
        var moduleHandle = moduleName is null ? IntPtr.Zero : GetModuleHandle(moduleName);

        _mouseHook = SetWindowsHookEx(WhMouseLl, _mouseProc, moduleHandle, 0);
        _keyboardHook = SetWindowsHookEx(WhKeyboardLl, _keyboardProc, moduleHandle, 0);

        if (_mouseHook == IntPtr.Zero || _keyboardHook == IntPtr.Zero)
        {
            Stop();
            throw new InvalidOperationException("Failed to install low-level mouse/keyboard hooks.");
        }
    }

    public void Stop()
    {
        if (_mouseHook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_mouseHook);
            _mouseHook = IntPtr.Zero;
        }

        if (_keyboardHook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_keyboardHook);
            _keyboardHook = IntPtr.Zero;
        }

        if (_rPressed)
        {
            _rPressed = false;
            RKeyStateChanged?.Invoke(false);
        }
    }

    private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && wParam.ToInt32() == WmLButtonDown)
        {
            var data = Marshal.PtrToStructure<MsLlHookStruct>(lParam);
            MouseClicked?.Invoke(data.Point.X, data.Point.Y, _rPressed);
        }

        return CallNextHookEx(_mouseHook, nCode, wParam, lParam);
    }

    private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var data = Marshal.PtrToStructure<KbdLlHookStruct>(lParam);
            var message = wParam.ToInt32();

            if (data.VirtualKeyCode == VkR)
            {
                if (message == WmKeyDown && !_rPressed)
                {
                    _rPressed = true;
                    RKeyStateChanged?.Invoke(true);
                }
                else if (message == WmKeyUp && _rPressed)
                {
                    _rPressed = false;
                    RKeyStateChanged?.Invoke(false);
                }
            }

            if (data.VirtualKeyCode == VkEscape && message == WmKeyDown)
            {
                EmergencyStopRequested?.Invoke();
            }
        }

        return CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
    }

    private delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MsLlHookStruct
    {
        public Point Point;
        public int MouseData;
        public int Flags;
        public int Time;
        public IntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KbdLlHookStruct
    {
        public int VirtualKeyCode;
        public int ScanCode;
        public int Flags;
        public int Time;
        public IntPtr ExtraInfo;
    }

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string lpModuleName);
}
