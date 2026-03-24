using System.Runtime.InteropServices;
using VisibleMouseMacro.Core.Models;
using VisibleMouseMacro.Core.Services;

namespace VisibleMouseMacro.Infrastructure.Playback;

public sealed class MacroPlayer : IMacroPlayer
{
    private CancellationTokenSource? _internalCts;

    public bool IsPlaying { get; private set; }

    public event Action<MouseEventItem>? EventPlayed;

    public async Task PlayAsync(MouseMacro macro, PlayMode mode, CancellationToken cancellationToken)
    {
        if (IsPlaying)
        {
            return;
        }

        if (macro.Events.Count == 0)
        {
            return;
        }

        _internalCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        IsPlaying = true;

        try
        {
            do
            {
                foreach (var item in macro.Events.OrderBy(e => e.Order))
                {
                    _internalCts.Token.ThrowIfCancellationRequested();

                    SetCursorPos(item.X, item.Y);
                    
                    // 使用SendInput API替代mouse_event
                    INPUT[] inputs = new INPUT[2];
                    inputs[0].type = INPUT_MOUSE;
                    inputs[0].mi.dx = 0;
                    inputs[0].mi.dy = 0;
                    inputs[0].mi.mouseData = 0;
                    inputs[0].mi.dwFlags = MOUSEEVENTF_LEFTDOWN;
                    inputs[0].mi.time = 0;
                    inputs[0].mi.dwExtraInfo = UIntPtr.Zero;

                    inputs[1].type = INPUT_MOUSE;
                    inputs[1].mi.dx = 0;
                    inputs[1].mi.dy = 0;
                    inputs[1].mi.mouseData = 0;
                    inputs[1].mi.dwFlags = MOUSEEVENTF_LEFTUP;
                    inputs[1].mi.time = 0;
                    inputs[1].mi.dwExtraInfo = UIntPtr.Zero;

                    SendInput(2, inputs, Marshal.SizeOf(typeof(INPUT)));
                    
                    // 添加一个小延迟，确保按下和释放事件被正确处理
                    await Task.Delay(50, _internalCts.Token);

                    EventPlayed?.Invoke(item);

                    var delay = item.DelayAfterMs < 0 ? 0 : item.DelayAfterMs;
                    await Task.Delay(delay, _internalCts.Token);
                }
            }
            while (mode == PlayMode.Loop && !_internalCts.Token.IsCancellationRequested);
        }
        finally
        {
            IsPlaying = false;
            _internalCts?.Dispose();
            _internalCts = null;
        }
    }

    public void Stop()
    {
        _internalCts?.Cancel();
    }

    private const int INPUT_MOUSE = 0;
    private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    private const uint MOUSEEVENTF_LEFTUP = 0x0004;

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public int type;
        public MOUSEINPUT mi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public int mouseData;
        public uint dwFlags;
        public int time;
        public UIntPtr dwExtraInfo;
    }

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);
}
