using VisibleMouseMacro.Core.Models;

namespace VisibleMouseMacro.Core.Services;

public interface IMacroPlayer
{
    bool IsPlaying { get; }

    event Action<MouseEventItem>? EventPlayed;

    Task PlayAsync(MouseMacro macro, PlayMode mode, CancellationToken cancellationToken);

    void Stop();
}
