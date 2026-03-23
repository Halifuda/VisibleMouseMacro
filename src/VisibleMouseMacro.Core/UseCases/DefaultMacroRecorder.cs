using VisibleMouseMacro.Core.Models;
using VisibleMouseMacro.Core.Services;

namespace VisibleMouseMacro.Core.UseCases;

public sealed class DefaultMacroRecorder : IMacroRecorder
{
    private readonly List<MouseEventItem> _events = new();

    public bool IsRecording { get; private set; }

    public IReadOnlyList<MouseEventItem> CurrentEvents => _events;

    public void StartRecording()
    {
        _events.Clear();
        IsRecording = true;
    }

    public MouseMacro StopRecording(bool keepResult)
    {
        IsRecording = false;

        if (!keepResult)
        {
            _events.Clear();
            return new MouseMacro();
        }

        var macro = new MouseMacro
        {
            Name = $"Macro {DateTime.Now:yyyy-MM-dd HH:mm:ss}",
            Events = _events.Select(e => e.Clone()).ToList(),
            IsSaved = false
        };

        _events.Clear();
        return macro;
    }

    public void HandleClick(int x, int y, bool isRPressed)
    {
        if (!IsRecording || !isRPressed)
        {
            return;
        }

        _events.Add(new MouseEventItem
        {
            Order = _events.Count + 1,
            X = x,
            Y = y
        });
    }
}
