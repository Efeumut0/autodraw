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

    // The size that was asked for, and the place on the screen that must not move while it changes.
    private readonly DispatcherTimer _sizeTimer;
    private double _percentage = 100;
    private PixelPoint? _sizeAnchor;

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
        PointerWheelChanged += OnWheel;
        NumberWheel.Attach(XPos, short.MinValue, short.MaxValue, 1);
        NumberWheel.Attach(YPos, short.MinValue, short.MaxValue, 1);
        _sizeTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
        _sizeTimer.Tick += (_, _) => ApplySize();
        // Without the focus, the arrow keys would go nowhere.
        Focusable = true;
        Opened += (_, _) => Focus();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _sizeTimer.Stop();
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
        if (e.Key is Key.Add or Key.OemPlus or Key.Subtract or Key.OemMinus)
        {
            var center = new PixelPoint(Position.X + (_inputBitmap?.Width ?? 0) / 2, Position.Y + (_inputBitmap?.Height ?? 0) / 2);
            ChangeSize(Math.Round(_percentage) + (e.Key is Key.Add or Key.OemPlus ? 1 : -1), center);
            e.Handled = true;
            return;
        }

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

    private async void StartDrawing()
    {
        if (_finished || _inputBitmap is null) return;
        // The last turn of the wheel may not be shown yet.
        if (_sizeTimer.IsEnabled) ApplySize();
        _finished = true;

        // Close first, otherwise the first clicks could land on this window.
        var screens = Screens;
        Close();
        if (_resume is null && _options is not null)
        {
            _options = await Koleative.Refresh(_options, screens);
            if (_options is null)
            {
                _inputBitmap.Dispose();
                ShowMainWindow();
                new MessageBox().ShowMessageBox(Loc.Get("Error"), Loc.Get("ErrorKoleativePanel"), "error");
                return;
            }
        }

        Drawing.Start(_inputBitmap, Drawing.LastPos, _actions, _colorHex, _resume, _options);
    }

    private void Cancel()
    {
        if (_finished) return;
        _finished = true;
        Close();
        _inputBitmap?.Dispose();
        ShowMainWindow();
    }

    private static void ShowMainWindow()
    {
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

    // Size

    /// <summary>A drawing that was started keeps its size, and so does one that is locked in its place.</summary>
    private bool CanResize => _resume is null && !_finished && (XLock.IsChecked != true || YLock.IsChecked != true);

    private void OnWheel(object? sender, PointerWheelEventArgs e)
    {
        e.Handled = true;
        ToolTip.SetIsOpen(PreviewImage, false);
        // Smaller steps for small images, where every percent is easier to see.
        var step = _percentage switch { < 20 => 1, < 100 => 2, < 200 => 5, _ => 10 };
        var target = e.Delta.Y > 0
            ? Math.Floor(_percentage / step + 0.001) * step + step
            : Math.Ceiling(_percentage / step - 0.001) * step - step;
        var mouse = e.GetPosition(this) * _scale;
        if (e.Delta.Y != 0) ChangeSize(target, Position + new PixelPoint((int)Math.Round(mouse.X), (int)Math.Round(mouse.Y)));
    }

    private void ChangeSize(double percentage, PixelPoint anchor)
    {
        if (!CanResize || MainWindow.CurrentMainWindow is not { } main) return;
        _percentage = Math.Clamp(percentage, 1, main.MaxPercentage);
        _sizeAnchor = anchor;
        // Processing takes a moment, so only the latest size is shown.
        _sizeTimer.Start();
    }

    private void ApplySize()
    {
        _sizeTimer.Stop();
        if (!CanResize || _inputBitmap is not { } old || MainWindow.CurrentMainWindow?.ResizeForPreview(_percentage) is not { } resized) return;

        var anchor = _sizeAnchor ?? Position;
        double partX = Math.Clamp((double)(anchor.X - Position.X) / old.Width, 0, 1);
        double partY = Math.Clamp((double)(anchor.Y - Position.Y) / old.Height, 0, 1);
        var position = new PixelPoint(
            Position.X + (XLock.IsChecked == true ? 0 : (int)Math.Round(partX * (old.Width - resized.Image.Width))),
            Position.Y + (YLock.IsChecked == true ? 0 : (int)Math.Round(partY * (old.Height - resized.Image.Height))));

        (_inputBitmap, _colorHex, _options) = resized;
        ShowImage();
        old.Dispose();
        MoveWindow(position);
        // The image can be dragged while the wheel is turned.
        _originalPoint = new Point((anchor.X - position.X) / _scale, (anchor.Y - position.Y) / _scale);
    }

    private void ShowImage()
    {
        var old = _renderedBitmap;
        _renderedBitmap = _inputBitmap!.ConvertToAvaloniaBitmap();
        PreviewImage.Source = _renderedBitmap;
        old?.Dispose();
        Width = _inputBitmap.Width / _scale;
        Height = _inputBitmap.Height / _scale;
        ShowSize();
    }

    /// <summary>Shows how large the image is, and how long it will take.</summary>
    public void ShowSize()
    {
        if (_inputBitmap is null) return;
        var size = $"{_inputBitmap.Width} × {_inputBitmap.Height}";
        if (_resume is not null || MainWindow.CurrentMainWindow is not { } main)
        {
            SizeText.Text = size;
            SizeBox.IsEnabled = false;
            return;
        }

        // A small image has no room for everything. The percentage is always there.
        SizeText.Text = $"%{Math.Round(_percentage)}";
        if (Width >= 160) SizeText.Text += $"   {size}" + (main.SizeIsLocked ? $" ({Loc.Get("PreviewLocked")})" : "");
        if (Width >= 260) SizeText.Text += $"   {main.EstimatedTime}";
        if (SizeBox.IsKeyboardFocusWithin) return;
        _isUpdatingPosition = true;
        SizeBox.Text = Math.Round(_percentage).ToString();
        _isUpdatingPosition = false;
    }

    private void SizeBox_OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        var percentage = Utils.ParseNumber(SizeBox.Text, 1, 500, 0);
        // The box itself is at the top left, so that corner stays.
        if (!_isUpdatingPosition && percentage > 0 && percentage != Math.Round(_percentage)) ChangeSize(percentage, Position);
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
        _percentage = MainWindow.CurrentMainWindow?.Percentage ?? 100;
        ShowImage();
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
