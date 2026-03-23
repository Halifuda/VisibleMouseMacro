using VisibleMouseMacro.Core.Models;
using VisibleMouseMacro.Core.Services;

namespace VisibleMouseMacro.Infrastructure.Hotkeys;

public sealed class HotkeyService : IHotkeyService
{
    public event Action<Guid, PlayMode>? HotkeyTriggered;

    public void Register(Guid macroId, string gesture, PlayMode mode)
    {
    }

    public void Unregister(Guid macroId)
    {
    }

    public void RaiseTriggered(Guid macroId, PlayMode mode)
    {
        HotkeyTriggered?.Invoke(macroId, mode);
    }
}
