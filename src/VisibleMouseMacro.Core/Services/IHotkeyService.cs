using VisibleMouseMacro.Core.Models;

namespace VisibleMouseMacro.Core.Services;

public interface IHotkeyService
{
    event Action<Guid, PlayMode>? HotkeyTriggered;

    void Register(Guid macroId, string gesture, PlayMode mode);

    void Unregister(Guid macroId);
}
