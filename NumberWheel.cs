using System;
using System.Globalization;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Autodraw;

/// <summary>Changes the number in a text box with the mouse wheel.</summary>
public static class NumberWheel
{
    /// <summary>Milliseconds without scrolling before a box that came under the mouse reacts to the wheel.</summary>
    private const int ScrollPause = 400;

    private static long _lastScroll;
    private static ScrollViewer? _scrolled;

    static NumberWheel()
    {
        InputElement.PointerWheelChangedEvent.AddClassHandler<TopLevel>((_, e) =>
        {
            // The boxes contain a scroll viewer of their own.
            if (!e.Handled || e.Source is not Avalonia.Visual source || source.FindAncestorOfType<TextBox>(true) is not null) return;
            _scrolled = source.GetSelfAndVisualAncestors().OfType<ScrollViewer>().FirstOrDefault(viewer => viewer.Extent.Height > viewer.Viewport.Height);
            _lastScroll = Environment.TickCount64;
        }, RoutingStrategies.Bubble, true);
    }

    /// <param name="step">What one notch of the wheel adds.</param>
    /// <param name="fallback">Where to start if the box is empty.</param>
    /// <param name="changed">Runs after the box has its new text.</param>
    public static void Attach(TextBox box, double min, double max, double step, double fallback = 0, Action? changed = null)
    {
        var turned = 0d;
        var queued = false;

        box.AddHandler(InputElement.PointerWheelChangedEvent, (_, e) =>
        {
            // Somebody who scrolls through the tab does not want to change what happens to pass under the mouse.
            if (_scrolled?.IsVisualAncestorOf(box) == true && Environment.TickCount64 - _lastScroll < ScrollPause)
            {
                _lastScroll = Environment.TickCount64;
                return;
            }

            e.Handled = true;
            // The explanation would cover what the number changes.
            foreach (var control in box.GetSelfAndVisualAncestors().OfType<Control>().Where(ToolTip.GetIsOpen)) ToolTip.SetIsOpen(control, false);
            // Touchpads report many small parts of a turn.
            if (Math.Sign(e.Delta.Y) != Math.Sign(turned)) turned = 0;
            turned += e.Delta.Y;
            if (queued || Math.Abs(turned) < 1) return;
            queued = true;
            // After the other turns that are already waiting, so that a large image does not fall behind the wheel.
            Dispatcher.UIThread.Post(Apply, DispatcherPriority.Background);
        }, RoutingStrategies.Tunnel);

        void Apply()
        {
            queued = false;
            var turns = Math.Truncate(turned);
            turned -= turns;
            if (turns == 0 || !box.IsEffectivelyEnabled) return;

            var old = box.Text?.Trim() ?? "";
            var unit = old.EndsWith('%') ? "%" : "";
            if (!double.TryParse(old.TrimEnd('%').Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
                number = fallback;
            var text = Math.Clamp(number + turns * step, min, max).ToString("0.##", CultureInfo.CurrentCulture) + unit;
            if (text == old) return;
            box.Text = text;
            changed?.Invoke();
        }
    }
}
