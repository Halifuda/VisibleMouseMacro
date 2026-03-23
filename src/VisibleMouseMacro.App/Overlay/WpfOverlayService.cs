using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using VisibleMouseMacro.Core.Models;
using VisibleMouseMacro.Core.Services;

namespace VisibleMouseMacro.App.Overlay;

public sealed class WpfOverlayService : IOverlayService
{
    private readonly OverlayWindow _window;
    private readonly Canvas _canvas;
    private readonly List<UIElement> _redMarkers = new();
    private bool _animationEnabled = true;

    public WpfOverlayService(OverlayWindow window)
    {
        _window = window;
        _canvas = window.Canvas;
    }

    public void ShowBlueMarker(int x, int y, string text)
    {
        if (!_animationEnabled)
        {
            return;
        }

        _window.Dispatcher.Invoke(() =>
        {
            _window.BringOverlayToFront();

            var point = ToCanvasPoint(x, y);
            var group = BuildMarker(
                point.X,
                point.Y,
                Color.FromRgb(36, 168, 255),
                text,
                isPersistent: false);

            _canvas.Children.Add(group);

            var timer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1.2)
            };

            timer.Tick += (_, _) =>
            {
                timer.Stop();
                _canvas.Children.Remove(group);
            };

            timer.Start();
        });
    }

    public void ShowRedMarker(int x, int y, int order)
    {
        _window.Dispatcher.Invoke(() =>
        {
            _window.BringOverlayToFront();

            var point = ToCanvasPoint(x, y);
            var group = BuildMarker(
                point.X,
                point.Y,
                Color.FromRgb(255, 81, 81),
                order.ToString(),
                isPersistent: true);

            _redMarkers.Add(group);
            _canvas.Children.Add(group);
        });
    }

    public void ShowRedMarkers(IReadOnlyList<MouseEventItem> events)
    {
        _window.Dispatcher.Invoke(() =>
        {
            _window.BringOverlayToFront();

            foreach (var marker in _redMarkers)
            {
                _canvas.Children.Remove(marker);
            }

            _redMarkers.Clear();
            foreach (var item in events.OrderBy(e => e.Order))
            {
                var point = ToCanvasPoint(item.X, item.Y);
                var group = BuildMarker(
                    point.X,
                    point.Y,
                    Color.FromRgb(255, 81, 81),
                    item.Order.ToString(),
                    isPersistent: true);
                _redMarkers.Add(group);
                _canvas.Children.Add(group);
            }
        });
    }

    public void ClearAllMarkers()
    {
        _window.Dispatcher.Invoke(() =>
        {
            _redMarkers.Clear();
            _canvas.Children.Clear();
        });
    }

    public void SetAnimationEnabled(bool enabled)
    {
        _animationEnabled = enabled;
    }

    private Point ToCanvasPoint(double screenX, double screenY)
    {
        return _window.PointFromScreen(new Point(screenX, screenY));
    }

    private static Grid BuildMarker(double x, double y, Color color, string label, bool isPersistent)
    {
        const double markerExtent = 42.0;
        var brush = new SolidColorBrush(color);

        var root = new Grid
        {
            Width = 84,
            Height = 84,
            IsHitTestVisible = false
        };

        var halo = new Ellipse
        {
            Width = 62,
            Height = 62,
            Fill = new SolidColorBrush(Color.FromArgb(isPersistent ? (byte)70 : (byte)45, color.R, color.G, color.B)),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        var ring = new Ellipse
        {
            Width = 36,
            Height = 36,
            Stroke = brush,
            StrokeThickness = 3,
            Fill = new SolidColorBrush(Color.FromArgb(20, 255, 255, 255)),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        var core = new Ellipse
        {
            Width = 6,
            Height = 6,
            Fill = brush,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        var crossHorizontal = new Line
        {
            X1 = 28,
            Y1 = 42,
            X2 = 56,
            Y2 = 42,
            Stroke = brush,
            StrokeThickness = 2.4
        };

        var crossVertical = new Line
        {
            X1 = 42,
            Y1 = 28,
            X2 = 42,
            Y2 = 56,
            Stroke = brush,
            StrokeThickness = 2.4
        };

        var badge = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, -22),
            Padding = new Thickness(8, 3, 8, 3),
            Background = new SolidColorBrush(Color.FromArgb(215, 7, 12, 22)),
            BorderBrush = brush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10)
        };

        badge.Child = new TextBlock
        {
            Text = label,
            Foreground = brush,
            FontWeight = FontWeights.SemiBold,
            FontSize = 12
        };

        root.Children.Add(halo);
        root.Children.Add(crossHorizontal);
        root.Children.Add(crossVertical);
        root.Children.Add(ring);
        root.Children.Add(core);
        root.Children.Add(badge);

        Canvas.SetLeft(root, x - markerExtent);
        Canvas.SetTop(root, y - markerExtent);
        return root;
    }
}
