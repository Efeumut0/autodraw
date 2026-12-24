using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using SharpHook;
using SkiaSharp;

namespace Autodraw;

public partial class Preview : Window
{
    private readonly double _scale = 1;
    private IReadOnlyList<InputAction> _actions = Array.Empty<InputAction>();
    private string _colorHex = "000000";
    private PlanOptions? _options;
    private UnfinishedDrawing? _resume;
    private bool _finished;
    private SKBitmap? _inputBitmap;
    private bool _isMoving;
    private bool _isUpdatingPosition; // Prevent recursive updates
    private Point _originalPoint;
    private Bitmap? _renderedBitmap;

    public Preview()
    {
        InitializeComponent();

        // The saved position can be off-screen, for example when a monitor was disconnected.
        var position = new PixelPoint((int)Drawing.LastPos.X, (int)Drawing.LastPos.Y);
        var screen = Screens.ScreenFromPoint(position);
        if (screen is null)
        {
            screen = Screens.Primary ?? Screens.All.FirstOrDefault();
            position = screen?.Bounds.TopLeft ?? default;
        }

        if (screen is not null)
        {
            position = new PixelPoint(Math.Min(position.X, screen.Bounds.Right - 64),
                Math.Min(position.Y, screen.Bounds.Bottom - 64));
            _scale = screen.Scaling;
        }

        MoveWindow(position);
        ToolTip.SetTip(PreviewImage, Loc.Get("Tip_Preview", Config.KeyName(Config.Keybind_StartDrawing),
            Config.KeyName(Config.Keybind_StopDrawing), Config.KeyName(Config.Keybind_LockPreview)));

        Closed += OnClosed;
        KeyDown += OnKeyDown;
        // Without the focus, the arrow keys would go nowhere.
        Focusable = true;
        Opened += (_, _) => Focus();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        Input.taskHook.KeyReleased -= Keybind;
        SavePosition();
        PreviewImage.Source = null;
        _renderedBitmap?.Dispose();
    }

    /// <summary>Moves the image by single pixels with the arrow keys.</summary>
    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Cancel();
            return;
        }

        // In a text box, they move the text cursor.
        if (e.Source is TextBox) return;
        var (x, y) = e.Key switch { Key.Left => (-1, 0), Key.Right => (1, 0), Key.Up => (0, -1), Key.Down => (0, 1), _ => (0, 0) };
        if ((x, y) == (0, 0)) return;
        e.Handled = true;
        MoveWindow(new PixelPoint(Position.X + (XLock.IsChecked == true ? 0 : x), Position.Y + (YLock.IsChecked == true ? 0 : y)));
    }

    private void Keybind(object? sender, KeyboardHookEventArgs e)
    {
        var key = e.Data.KeyCode;
        if (key == Config.Keybind_StartDrawing) Dispatcher.UIThread.Post(StartDrawing);
        else if (key == Config.Keybind_StopDrawing) Dispatcher.UIThread.Post(Cancel);
        else if (key == Config.Keybind_LockPreview) Dispatcher.UIThread.Post(ToggleLock);
    }

    private void StartDrawing()
    {
        if (_finished || _inputBitmap is null) return;
        _finished = true;

        // Close first, otherwise the first clicks could land on this window.
        Close();
        Drawing.Start(_inputBitmap, Drawing.LastPos, _actions, _colorHex, _resume, _options);
    }

    private void Cancel()
    {
        if (_finished) return;
        _finished = true;
        Close();
        _inputBitmap?.Dispose();
        if (MainWindow.CurrentMainWindow is not { } main) return;
        main.WindowState = WindowState.Normal;
        main.Activate();
    }

    private void ToggleLock()
    {
        var locked = XLock.IsChecked != true || YLock.IsChecked != true;
        XLock.IsChecked = locked;
        YLock.IsChecked = locked;
    }

    /// <summary>Shows the image. The preview becomes the owner of the bitmap.</summary>
    /// <param name="resume">The stopped drawing to continue, or null to draw everything.</param>
    /// <param name="options">How to draw the image. Not used when a drawing is continued.</param>
    public void ReadyDraw(SKBitmap bitmap, IReadOnlyList<InputAction> actions, string colorHex,
        UnfinishedDrawing? resume = null, PlanOptions? options = null)
    {
        _resume = resume;
        _options = options;
        _inputBitmap = bitmap;
        _actions = actions;
        _colorHex = colorHex;
        _renderedBitmap = bitmap.ConvertToAvaloniaBitmap();
        PreviewImage.Source = _renderedBitmap;

        Width = bitmap.Width / _scale;
        Height = bitmap.Height / _scale;

        Show();
        Input.taskHook.KeyReleased += Keybind;
    }

    private void MoveWindow(PixelPoint position)
    {
        Position = position;
        Drawing.LastPos = new Vector2(position.X, position.Y);
        _isUpdatingPosition = true;
        XPos.Text = position.X.ToString();
        YPos.Text = position.Y.ToString();
        _isUpdatingPosition = false;
    }

    private static void SavePosition()
    {
        Config.SetEntry("Preview_LastLockedX", ((int)Drawing.LastPos.X).ToString());
        Config.SetEntry("Preview_LastLockedY", ((int)Drawing.LastPos.Y).ToString());
    }

    private void PreviewImage_OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        _isMoving = true;
        _originalPoint = e.GetPosition(this);
        ToolTip.SetIsOpen(PreviewImage, false);
    }

    private void PreviewImage_OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _isMoving = false;
    }

    // Thanks GMas0124816 on GitHub. Previous method was too buggy, and BeginMoveDrag doesnt allow locking of X / Y axis.
    private void InputElement_OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_isMoving) return;
        // Pointer positions are in scaled units, window positions are in pixels.
        var moved = (e.GetPosition(this) - _originalPoint) * _scale;
        MoveWindow(new PixelPoint(
            Position.X + (XLock.IsChecked == true ? 0 : (int)moved.X),
            Position.Y + (YLock.IsChecked == true ? 0 : (int)moved.Y)));
    }

    private void Position_OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_isUpdatingPosition) return;
        // Ignore unfinished input such as an empty box or a single minus sign.
        if (!short.TryParse(XPos.Text, out var x) || !short.TryParse(YPos.Text, out var y)) return;
        Position = new PixelPoint(x, y);
        Drawing.LastPos = new Vector2(x, y);
    }

    private void XLock_OnIsCheckedChanged(object? sender, RoutedEventArgs e)
    {
        XPos.IsEnabled = XLock.IsChecked == false;
    }

    private void YLock_OnIsCheckedChanged(object? sender, RoutedEventArgs e)
    {
        YPos.IsEnabled = YLock.IsChecked == false;
    }

    private void Button_OnClick(object? sender, RoutedEventArgs e)
    {
        EditPanel.IsVisible = !EditPanel.IsVisible;
    }
}
