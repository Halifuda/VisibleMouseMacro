namespace VisibleMouseMacro.Core.Models;

public sealed class MouseEventItem
{
    public int Order { get; set; }

    public int X { get; set; }

    public int Y { get; set; }

    public int DelayAfterMs { get; set; } = 200;

    public MouseEventItem Clone()
    {
        return new MouseEventItem
        {
            Order = Order,
            X = X,
            Y = Y,
            DelayAfterMs = DelayAfterMs
        };
    }
}
