using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Autodraw;

/// <summary>Covers a screen, and lets the user drag a box over it. The game below it does not get the clicks.</summary>
public class AreaPicker : Window
{
    private const int Smallest = 8;

    private static readonly List<AreaPicker> Open = new();
    private static Action<PixelRect?>? _picked;

    private readonly Rectangle _box = new()
    {
        Stroke = Brushes.DeepSkyBlue, StrokeThickness = 2, Fill = new SolidColorBrush(0x3000BFFF), IsVisible = false
    };

    private Point? _start;

    private AreaPicker(PixelRect screen, double scaling)
    {
        SystemDecorations = SystemDecorations.None;
        TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent };
        Background = new SolidColorBrush(0x60000000);
        Topmost = true;
        ShowInTaskbar = false;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Position = screen.Position;
        Width = screen.Width / scaling;
        Height = screen.Height / scaling;
        Cursor = new Cursor(StandardCursorType.Cross);

        var canvas = new Canvas();
        canvas.Children.Add(_box);
        Content = new Panel
        {
            Children =
            {
                canvas,
                new Border
                {
                    Background = new SolidColorBrush(0xE0202020), CornerRadius = new CornerRadius(6), Padding = new Thickness(16, 10),
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, 24), IsHitTestVisible = false,
                    Child = new TextBlock { Text = Loc.Get("AreaHint"), Foreground = Brushes.White, FontSize = 15 }
                }
            }
        };

        PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) _start = e.GetPosition(this);
            else Finish(null);
        };
        PointerMoved += (_, e) =>
        {
            if (_start is not { } start) return;
            var area = new Rect(start, e.GetPosition(this)).Normalize();
            _box.IsVisible = true;
            _box.Width = area.Width;
            _box.Height = area.Height;
            Canvas.SetLeft(_box, area.X);
            Canvas.SetTop(_box, area.Y);
        };
        PointerReleased += (_, e) =>
        {
            if (_start is not { } start) return;
            _start = null;
            var area = new Rect(start, e.GetPosition(this)).Normalize();
            var topLeft = this.PointToScreen(area.TopLeft);
            var bottomRight = this.PointToScreen(area.BottomRight);
            _box.IsVisible = false;
            // A click without dragging was probably an accident, so keep waiting.
            if (bottomRight.X - topLeft.X < Smallest || bottomRight.Y - topLeft.Y < Smallest) return;
            Finish(new PixelRect(topLeft, bottomRight));
        };
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) Finish(null);
        };
        // For example with Alt+F4.
        Closed += (_, _) =>
        {
            if (Open.Contains(this)) Finish(null);
        };
    }

    public static bool IsOpen => Open.Count > 0;

    /// <param name="picked">Gets the area in pixels, or null if the user cancelled.</param>
    public static void Start(Window owner, Action<PixelRect?> picked)
    {
        if (IsOpen) return;
        _picked = picked;
        Open.AddRange(owner.Screens.All.Select(screen => new AreaPicker(screen.Bounds, screen.Scaling)));
        foreach (var window in Open) window.Show();
        Open.FirstOrDefault()?.Activate();
    }

    public static void Finish(PixelRect? area)
    {
        if (!IsOpen) return;
        var windows = Open.ToList();
        Open.Clear();
        foreach (var window in windows) window.Close();
        var picked = _picked;
        _picked = null;
        picked?.Invoke(area);
    }
}
