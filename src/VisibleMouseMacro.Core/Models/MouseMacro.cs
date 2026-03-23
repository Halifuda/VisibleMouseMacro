namespace VisibleMouseMacro.Core.Models;

public sealed class MouseMacro
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = "New Macro";

    public List<MouseEventItem> Events { get; set; } = new();

    public string? HotkeyGesture { get; set; }

    public PlayMode DefaultPlayMode { get; set; } = PlayMode.Once;

    public bool IsSaved { get; set; }

    public int DefaultIntervalMs { get; set; } = 200;
}
