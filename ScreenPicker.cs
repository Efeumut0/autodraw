using System;
using System.Numerics;
using Avalonia;
using Avalonia.Threading;
using SharpHook;
using SharpHook.Native;

namespace Autodraw;

/// <summary>Lets the user click on other programs, and reports where they clicked and which colour was there.</summary>
public static class ScreenPicker
{
    private static Action<Vector2, string?>? _picked;
    private static Action? _stopped;
    private static DrawDataDisplay? _hint;
    private static bool _once;

    public static bool IsActive => _picked is not null;

    /// <param name="hint">Shown on the screen while picking.</param>
    /// <param name="once">Stop after the first click. Otherwise it goes on until Escape is pressed.</param>
    /// <param name="picked">Runs on the UI thread. The colour is null if it cannot be read.</param>
    /// <param name="stopped">Runs on the UI thread when picking ended for any reason.</param>
    public static void Start(string hint, bool once, Action<Vector2, string?> picked, Action stopped)
    {
        Stop();
        _picked = picked;
        _stopped = stopped;
        _once = once;

        _hint = new DrawDataDisplay { Width = 460, Height = 60, Background = Avalonia.Media.Brush.Parse("#D0202020") };
        _hint.DataDisplayText.Text = hint;
        _hint.DataDisplayText.Margin = new Thickness(12, 10);
        if (_hint.Screens.Primary is { } screen)
            _hint.Position = new PixelPoint(screen.WorkingArea.Center.X - (int)(230 * screen.Scaling), screen.WorkingArea.Y + 8);
        _hint.Show();

        Input.taskHook.MousePressed += OnMousePressed;
        Input.taskHook.KeyPressed += OnKeyPressed;
    }

    public static void Stop()
    {
        if (!IsActive) return;
        Input.taskHook.MousePressed -= OnMousePressed;
        Input.taskHook.KeyPressed -= OnKeyPressed;
        _hint?.Close();
        _hint = null;
        _picked = null;
        var stopped = _stopped;
        _stopped = null;
        stopped?.Invoke();
    }

    // These run on a thread of the global hook.
    private static void OnMousePressed(object? sender, MouseHookEventArgs e)
    {
        if (e.Data.Button != MouseButton.Button1) return;
        var position = new Vector2(e.Data.X, e.Data.Y);
        // AutoDraw itself stays usable, for example to press the button that ends picking.
        if (Native.IsOwnWindow(position)) return;
        // Read it at once, the click can change what is shown there.
        var color = Native.ScreenColor(position);
        Dispatcher.UIThread.Post(() => Pick(position, color));
    }

    private static void OnKeyPressed(object? sender, KeyboardHookEventArgs e)
    {
        if (e.Data.KeyCode == KeyCode.VcEscape) Dispatcher.UIThread.Post(Stop);
    }

    public static void Pick(Vector2 position, string? color)
    {
        _picked?.Invoke(position, color);
        if (_once) Stop();
    }
}
