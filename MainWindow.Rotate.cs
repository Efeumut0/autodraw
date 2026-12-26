using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using SkiaSharp;

namespace Autodraw;

// Rotating the image by any angle.
public partial class MainWindow
{
    /// <summary>The image before it was rotated. Every angle starts from it, so that trying angles does not blur it.</summary>
    private record RotationStart(SKBitmap Raw, EditLayer? Edits, int Width, int Height, EditStep Step);

    private RotationStart? _rotationStart;
    private DispatcherTimer? _rotateTimer;
    private double _angle;
    private bool _showingAngle, _rotating;

    // The place around which the mouse turns the image, and where it started.
    private Point _rotateCenter;
    private double _rotateFrom, _angleFrom;

    private void SetUpRotation()
    {
        // Large images take a moment, so only the latest angle is shown.
        _rotateTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(25) };
        _rotateTimer.Tick += (_, _) => RotateNow();

        ToolRotate.Click += (_, _) => SelectTool(EditTool.Rotate);
        RotateDone.Click += (_, _) => KeepTypedAngle();
        RotateCancel.Click += (_, _) => CancelRotation();
        AngleSlider.ValueChanged += (_, _) =>
        {
            if (!_showingAngle) SetAngle(AngleSlider.Value);
        };
        AngleText.TextChanged += (_, _) =>
        {
            if (!_showingAngle && ParseAngle(AngleText.Text) is { } angle) SetAngle(angle, false);
        };
        NumberWheel.Attach(AngleText, -180, 180, 1);
        AngleText.LostFocus += (_, _) => ShowAngle(true);
        AngleText.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            KeepTypedAngle();
        };
    }

    private void KeepTypedAngle()
    {
        if (ParseAngle(AngleText.Text) is { } angle) SetAngle(angle);
        SelectTool(EditTool.Move);
    }

    /// <summary>Accepts 12.5 and 12,5. Full turns are left out, so 270 is the same as -90.</summary>
    private static double? ParseAngle(string? text)
    {
        if (!double.TryParse(text?.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var angle) ||
            !double.IsFinite(angle)) return null;
        return NormalizeAngle(angle);
    }

    private static double NormalizeAngle(double angle)
    {
        angle = Math.Round(Math.IEEERemainder(angle, 360), 2);
        return angle == -180 ? 180 : angle;
    }

    /// <param name="showText">False while the user is typing, because the text must not change then.</param>
    private void SetAngle(double angle, bool showText = true)
    {
        if (_rawBitmap is null || angle == _angle) return;
        _angle = angle;
        ShowAngle(showText);
        _rotateTimer?.Start();
    }

    private void ShowAngle(bool showText)
    {
        _showingAngle = true;
        AngleSlider.Value = _angle;
        if (showText) AngleText.Text = _angle.ToString("0.##", CultureInfo.CurrentCulture);
        _showingAngle = false;
    }

    private void RotateNow()
    {
        _rotateTimer?.Stop();
        if (_rawBitmap is null || _preFxBitmap is null) return;
        if (_rotationStart is null)
        {
            if (_angle == 0) return;
            RememberStep();
            var raw = _rawBitmap;
            int width = _preFxBitmap.Width, height = _preFxBitmap.Height;
            // A stretched image has to be turned the way it looks, otherwise it would become slanted.
            var straightHeight = Math.Max(1, (int)Math.Round((double)height * raw.Width / width));
            if (Math.Abs((double)raw.Height * width / raw.Width - height) > 1)
                raw = raw.Resize(new SKSizeI(raw.Width, straightHeight), SKFilterQuality.High);
            _rotationStart = new RotationStart(raw, _edits?.Resize(width, height), width, height, _undo[^1]);
        }

        var start = _rotationStart;
        // The previous angle is not needed anymore. The original belongs to the undo list.
        if (_rawBitmap != start.Raw && _rawBitmap != start.Step.Raw) _rawBitmap.Dispose();
        _rawBitmap = EditLayer.Rotate(start.Raw, _angle);
        _edits = start.Edits?.Rotate(_angle);

        var size = EditLayer.RotatedSize(start.Width, start.Height, _angle);
        var limit = Math.Min(1, (double)MaxImageSize / Math.Max(size.Width, size.Height));
        _rotating = true;
        try
        {
            SetLocks(0, 0);
            RebuildImage(Math.Max(1, (int)(size.Width * limit)), Math.Max(1, (int)(size.Height * limit)));
        }
        finally
        {
            _rotating = false;
        }

        ShowSize();
    }

    /// <summary>Goes back to the image from before it was rotated.</summary>
    private void CancelRotation()
    {
        _rotateTimer?.Stop();
        if (_rotationStart is { } start)
        {
            // Undo would offer to repeat it, which is not useful for something that was cancelled.
            _undo.Remove(start.Step);
            var turned = _rawBitmap;
            _rawBitmap = start.Step.Raw;
            _edits = start.Step.Edits;
            SetLocks(start.Step.WidthLock, start.Step.HeightLock);
            RebuildImage(start.Step.Width, start.Step.Height);
            turned?.Dispose();
            ShowSize();
        }

        SelectTool(EditTool.Move);
    }

    /// <summary>Shows the last angle if that did not happen yet, and keeps it.</summary>
    private void FinishRotation()
    {
        if (_rotateTimer?.IsEnabled == true) RotateNow();
        EndRotation();
    }

    /// <summary>Keeps the image as it is now. The next angle starts from here.</summary>
    private void EndRotation()
    {
        _rotateTimer?.Stop();
        if (_rotationStart is { } start && start.Raw != start.Step.Raw) start.Raw.Dispose();
        _rotationStart = null;
        _angle = 0;
        ShowAngle(true);
    }

    private double AngleOfMouse(PointerEventArgs e)
    {
        var line = e.GetPosition(ImagePreview) - _rotateCenter;
        return Math.Atan2(line.Y, line.X) * 180 / Math.PI;
    }

    private void StartRotating(PointerEventArgs e)
    {
        _rotateCenter = new Rect(ImagePreview.Bounds.Size).Center;
        _rotateFrom = AngleOfMouse(e);
        _angleFrom = _angle;
    }

    private void RotateTo(PointerEventArgs e)
    {
        var angle = _angleFrom + AngleOfMouse(e) - _rotateFrom;
        // Shift stops at round angles.
        angle = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? Math.Round(angle / 15) * 15 : Math.Round(angle, 1);
        SetAngle(NormalizeAngle(angle));
    }
}
