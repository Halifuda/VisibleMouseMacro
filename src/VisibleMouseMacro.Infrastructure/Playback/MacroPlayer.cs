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
                    mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, UIntPtr.Zero);
                    mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);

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

    private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    private const uint MOUSEEVENTF_LEFTUP = 0x0004;

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    private static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);
}
