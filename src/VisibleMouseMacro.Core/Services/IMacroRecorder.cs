using VisibleMouseMacro.Core.Models;

namespace VisibleMouseMacro.Core.Services;

public interface IMacroRecorder
{
    bool IsRecording { get; }

    void StartRecording();

    MouseMacro StopRecording(bool keepResult);

    void HandleClick(int x, int y, bool isRPressed);

    IReadOnlyList<MouseEventItem> CurrentEvents { get; }
}
