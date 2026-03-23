using VisibleMouseMacro.Core.Models;
using VisibleMouseMacro.Core.Services;

namespace VisibleMouseMacro.Infrastructure.Overlay;

public sealed class OverlayService : IOverlayService
{
    public void ShowBlueMarker(int x, int y, string text)
    {
    }

    public void ShowRedMarker(int x, int y, int order)
    {
    }

    public void ShowRedMarkers(IReadOnlyList<MouseEventItem> events)
    {
    }

    public void ClearAllMarkers()
    {
    }

    public void SetAnimationEnabled(bool enabled)
    {
    }
}
