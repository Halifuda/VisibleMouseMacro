using VisibleMouseMacro.Core.Models;

namespace VisibleMouseMacro.Core.Services;

public interface IInputHookService
{
    event Action<int, int, bool>? MouseClicked;

    event Action<bool>? RKeyStateChanged;

    event Action? EmergencyStopRequested;

    void Start();

    void Stop();
}
