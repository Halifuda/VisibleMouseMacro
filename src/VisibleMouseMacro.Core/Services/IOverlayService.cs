using VisibleMouseMacro.Core.Models;

namespace VisibleMouseMacro.Core.Services;

public interface IOverlayService
{
    void ShowBlueMarker(int x, int y, string text);

    void ShowRedMarker(int x, int y, int order);

    void ShowRedMarkers(IReadOnlyList<MouseEventItem> events);

    void ClearAllMarkers();

    void SetAnimationEnabled(bool enabled);
}
