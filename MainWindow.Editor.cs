using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using SkiaSharp;
using UVtools.AvaloniaControls;

namespace Autodraw;

// The image, and the tools above it.
public partial class MainWindow
{
    private enum EditTool
    {
        Move,
        Eraser,
        Pencil,
        PieceEraser,
        Crop,
        Rotate
    }

    private record EditStep(SKBitmap Raw, EditLayer? Edits, int Width, int Height, int WidthLock, int HeightLock);

    private const int MaxUndoSteps = 50;
    private const long MaxUndoBytes = 256L << 20;

    // The opened image, and the same image in the chosen size.
    private SKBitmap? _rawBitmap;
    private SKBitmap? _preFxBitmap;

    // The result of "Process Image", before and after the edits by hand. Both are null until it is pressed.
    private SKBitmap? _filteredBitmap;
    private SKBitmap? _processedBitmap;

    // What is shown until the image is processed: the image in the chosen size with the edits.
    private SKBitmap? _editedBitmap;

    private EditLayer? _edits;
    private EditLayer? _scaledEdits;
    private WriteableBitmap? _displayedBitmap;

    private readonly List<EditStep> _undo = new();
    private readonly List<EditStep> _redo = new();
    private EditTool _tool = EditTool.Move;
    private Point? _lastPoint;
    private Point _cropStart;

    // Where the last line ended. Shift continues from there with a straight line.
    private Point? _lastPainted;

    private SKBitmap? VisibleBitmap => _processedBitmap ?? _editedBitmap;

    private void SetUpEditor()
    {
        ToolMove.Click += (_, _) => SelectTool(EditTool.Move);
        ToolEraser.Click += (_, _) => SelectTool(EditTool.Eraser);
        ToolPencil.Click += (_, _) => SelectTool(EditTool.Pencil);
        ToolPiece.Click += (_, _) => SelectTool(EditTool.PieceEraser);
        ToolCrop.Click += (_, _) => SelectTool(EditTool.Crop);
        SetUpRotation();
        ToolRotateLeft.Click += (_, _) => TurnImage(ImageTurn.Left);
        ToolRotateRight.Click += (_, _) => TurnImage(ImageTurn.Right);
        ToolMirror.Click += (_, _) => TurnImage(ImageTurn.Mirror);
        ToolFlip.Click += (_, _) => TurnImage(ImageTurn.Flip);
        ToolUndo.Click += (_, _) => Undo();
        ToolRedo.Click += (_, _) => Redo();
        CropApply.Click += (_, _) => CropImage();
        CropCancel.Click += (_, _) => SelectTool(EditTool.Move);
        SpecksButton.Click += (_, _) => EraseSpecks();
        ToolSize.ValueChanged += (_, _) => ShowTool();

        // Before the image box, which would move the image instead.
        ImagePreview.AddHandler(PointerPressedEvent, EditorOnPointerPressed, RoutingStrategies.Tunnel);
        ImagePreview.AddHandler(PointerMovedEvent, EditorOnPointerMoved, RoutingStrategies.Tunnel, true);
        ImagePreview.AddHandler(PointerReleasedEvent, EditorOnPointerReleased, RoutingStrategies.Tunnel, true);
        ImagePreview.PointerExited += (_, _) => BrushCursor.IsVisible = false;
        ImagePreview.PointerCaptureLost += (_, _) => _lastPoint = null;

        ImagePreview.AddHandler(PointerWheelChangedEvent, (_, e) =>
        {
            if (_tool is not (EditTool.Eraser or EditTool.Pencil) || !e.KeyModifiers.HasFlag(KeyModifiers.Control)) return;
            // Without Ctrl, the wheel zooms.
            ToolSize.Value += Math.Sign(e.Delta.Y) * Math.Max(1, Math.Round(ToolSize.Value / 8));
            ShowBrushCursor(e.GetPosition(BrushLayer));
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
        ImagePreview.DoubleTapped += (_, _) =>
        {
            if (_tool == EditTool.Move) ImagePreview.ZoomToFit();
        };

        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape && _tool == EditTool.Rotate) CancelRotation();
            else if (e.Key == Key.Escape) SelectTool(EditTool.Move);
            else if (e.Key == Key.Enter && _tool == EditTool.Crop) CropImage();
            else if (e.Key == Key.Enter && _tool == EditTool.Rotate) SelectTool(EditTool.Move);

            if (!e.KeyModifiers.HasFlag(KeyModifiers.Control)) return;
            if (e.Key == Key.Z && !e.KeyModifiers.HasFlag(KeyModifiers.Shift)) Undo();
            else if (e.Key is Key.Y or Key.Z) Redo();
            else if (e.Key == Key.O) OpenButtonOnClick(null, e);
            else if (e.Key == Key.S) ImageSaveImageOnClick(null, e);
        };

        AddHandler(DragDrop.DragOverEvent, (_, e) =>
            e.DragEffects = e.Data.Contains(DataFormats.Files) || e.Data.Contains(DataFormats.Text) ? DragDropEffects.Copy : DragDropEffects.None);
        AddHandler(DragDrop.DropEvent, (_, e) =>
        {
            if (e.Data.GetFiles()?.FirstOrDefault()?.TryGetLocalPath() is { } path) OpenDroppedFile(path);
            else if (e.Data.GetText() is { } text && ImageTools.IsAddress(text)) _ = ImportAddress(text);
        });

        SelectTool(EditTool.Move);
    }

    private void OpenDroppedFile(string path)
    {
        if (path.EndsWith(".drawcfg", StringComparison.OrdinalIgnoreCase)) LoadConfig(path);
        else ImportImage(path);
    }

    // Image

    public void ImportImage(string? path, byte[]? img = null)
    {
        SKBitmap? decoded = null;
        try
        {
            decoded = ImageTools.Decode(img ?? File.ReadAllBytes(path ?? ""));
        }
        catch (Exception ex)
        {
            Utils.Log(ex);
        }

        if (decoded is null || decoded.Width < 1 || decoded.Height < 1)
        {
            ShowError(Loc.Get("ErrorBadImage"));
            return;
        }

        OpenImage(decoded);
    }

    /// <summary>Shows a new image. The window becomes the owner of the bitmap.</summary>
    public void OpenImage(SKBitmap image)
    {
        ClearImage();
        _rawBitmap = image.NormalizeColor();
        // A photo is often larger than the screen, where it could not be drawn.
        var fit = Screens.Primary is { } screen
            ? Math.Min(1, 0.9 * Math.Min((double)screen.WorkingArea.Width / _rawBitmap.Width, (double)screen.WorkingArea.Height / _rawBitmap.Height))
            : 1;
        ResizeImage(_rawBitmap.Width * fit, _rawBitmap.Height * fit);
        ShowSize();
    }

    private void ProcessButtonOnClick(object? sender, RoutedEventArgs e)
    {
        if (_preFxBitmap is null) ShowError(Loc.Get("ErrorNoImage"));
        else if (UsesColors && _advanced.Palette.All(color => color.Skip)) ShowError(Loc.Get("ErrorNoPalette"));
        else ProcessImage();
    }

    /// <summary>Applies the filters, or the palette, and shows the result.</summary>
    private void ProcessImage()
    {
        if (_preFxBitmap is null) return;
        _filteredBitmap?.Dispose();
        // The last colour of the palette can be deleted after the image was processed.
        _palette = UsesColors && _advanced.Palette.Any(color => !color.Skip) ? _advanced.Palette.Select(color => color.Copy()).ToList() : null;
        _filteredBitmap = CurrentLook().Apply(_preFxBitmap);
        ShowImage();
    }

    private void ClearImage()
    {
        StopPlay();
        EndRotation();
        _sliderTimer.Stop();
        foreach (var raw in _undo.Concat(_redo).Select(step => step.Raw).Append(_rawBitmap).Distinct()) raw?.Dispose();
        _undo.Clear();
        _redo.Clear();
        foreach (var bitmap in new[] { _preFxBitmap, _filteredBitmap, _processedBitmap, _editedBitmap }) bitmap?.Dispose();
        _rawBitmap = _preFxBitmap = _filteredBitmap = _processedBitmap = _editedBitmap = null;
        _edits = _scaledEdits = null;
        ShowImage();
        SelectTool(EditTool.Move);
    }

    private void ResizeImage(double width, double height)
    {
        if (_rawBitmap is null) return;

        // Shrink both sides together, so that hitting the limit does not distort the image.
        var limit = Math.Min(1, MaxImageSize / Math.Max(width, height));
        var newWidth = _widthLock > 0 ? _widthLock : Math.Max(1, (int)Math.Round(width * limit));
        var newHeight = _heightLock > 0 ? _heightLock : Math.Max(1, (int)Math.Round(height * limit));
        if (_preFxBitmap?.Width != newWidth || _preFxBitmap.Height != newHeight) RebuildImage(newWidth, newHeight);
    }

    private void RebuildImage(int width, int height)
    {
        if (_rawBitmap is null) return;
        // Any other change of the image keeps the angle that was reached.
        if (!_rotating) EndRotation();
        _lastPainted = null;
        _preFxBitmap?.Dispose();
        _preFxBitmap = width == _rawBitmap.Width && height == _rawBitmap.Height
            ? _rawBitmap.Copy()
            : _rawBitmap.Resize(new SKSizeI(width, height), SKFilterQuality.High);
        ImagePreview.SelectNone();

        if (_filteredBitmap is not null) ProcessImage();
        else ShowImage();
    }

    /// <summary>Combines the image with the edits and shows it.</summary>
    private void ShowImage()
    {
        StopPlay();
        if ((_filteredBitmap ?? _preFxBitmap) is not { } source)
        {
            ImagePreview.Image = null;
            _displayedBitmap?.Dispose();
            _displayedBitmap = null;
            ShowTool();
            UpdateEstimate();
            return;
        }

        _processedBitmap?.Dispose();
        _editedBitmap?.Dispose();
        _processedBitmap = _editedBitmap = null;
        var visible = source.Copy();
        if (_filteredBitmap is not null) _processedBitmap = visible;
        else _editedBitmap = visible;

        _scaledEdits = _edits?.Resize(source.Width, source.Height);
        ShowArea(new PixelRect(0, 0, source.Width, source.Height));
        ShowTool();
        UpdateEstimate();
    }

    /// <summary>Applies the edits in this area and copies it to the screen.</summary>
    private void ShowArea(PixelRect area)
    {
        if ((_filteredBitmap ?? _preFxBitmap) is not { } source || VisibleBitmap is not { } visible) return;

        if (_playTimer is not null)
        {
            // Stopping shows the whole image, which contains this area.
            StopPlay();
            return;
        }

        if (_scaledEdits is not null)
        {
            var look = CurrentLook();
            _scaledEdits.Apply(source, visible, area, _filteredBitmap is not null ? look.Erased : EditLayer.White,
                look.Pencil(_filteredBitmap is not null));
        }

        // Changing the pixels of the same picture keeps the zoom and the position.
        var old = _displayedBitmap;
        var isNew = old is null || old.PixelSize != new PixelSize(visible.Width, visible.Height);
        if (isNew)
            _displayedBitmap = new WriteableBitmap(new PixelSize(visible.Width, visible.Height), new Vector(96, 96),
                PixelFormat.Bgra8888, AlphaFormat.Premul);

        // Parts that are not drawn show the colour of the canvas, otherwise dark lines could not be seen.
        CopyToScreen(EditLayer.Pixels(visible), visible.Width, area, _filteredBitmap is not null && _palette is not null ? CanvasColor : 0);

        if (isNew)
        {
            ImagePreview.Image = _displayedBitmap;
            old?.Dispose();
        }
        else
        {
            ImagePreview.TriggerRender();
        }
    }

    // Undo

    private EditStep? CurrentStep()
    {
        return _rawBitmap is null || _preFxBitmap is null
            ? null
            : new EditStep(_rawBitmap, _edits, _preFxBitmap.Width, _preFxBitmap.Height, _widthLock, _heightLock);
    }

    /// <summary>Has to be called before every change. The edits that are stored here must not be changed anymore.</summary>
    private void RememberStep()
    {
        if (CurrentStep() is not { } step) return;
        _undo.Add(step);
        _redo.Clear();

        var bytes = _undo.Sum(old => old.Edits?.Bytes ?? 0);
        while (_undo.Count > MaxUndoSteps || (bytes > MaxUndoBytes && _undo.Count > 1))
        {
            bytes -= _undo[0].Edits?.Bytes ?? 0;
            _undo.RemoveAt(0);
        }
    }

    private void Undo()
    {
        GoToStep(_undo, _redo);
    }

    private void Redo()
    {
        GoToStep(_redo, _undo);
    }

    private void GoToStep(List<EditStep> from, List<EditStep> to)
    {
        if (_lastPoint is not null) return;
        FinishRotation();
        if (from.Count == 0 || CurrentStep() is not { } current) return;
        var step = from[^1];
        from.RemoveAt(from.Count - 1);
        to.Add(current);

        _edits = step.Edits;
        if (step.Raw == _rawBitmap)
        {
            // Only pixels were edited, so a size that was chosen afterwards stays.
            ShowImage();
            return;
        }

        _rawBitmap = step.Raw;
        SetLocks(step.WidthLock, step.HeightLock);
        RebuildImage(step.Width, step.Height);
        ShowSize();
    }

    private void SetLocks(int width, int height)
    {
        _widthLock = width;
        _heightLock = height;
        ShowLock(WidthLockImage, width > 0);
        ShowLock(HeightLockImage, height > 0);
    }

    /// <summary>Edits of the current size that can be changed.</summary>
    private EditLayer EditableLayer(SKBitmap visible)
    {
        _edits = _edits is null
            ? new EditLayer(visible.Width, visible.Height)
            : _edits.Width == visible.Width && _edits.Height == visible.Height
                ? _edits.Clone()
                : _edits.Resize(visible.Width, visible.Height);
        return _scaledEdits = _edits;
    }

    // Changes of the whole image

    private void TurnImage(ImageTurn turn)
    {
        FinishRotation();
        if (_rawBitmap is null || _preFxBitmap is null) return;
        RememberStep();
        _rawBitmap = EditLayer.Turn(_rawBitmap, turn);
        _edits = _edits?.Turn(turn);
        if (EditLayer.KeepsSize(turn))
        {
            RebuildImage(_preFxBitmap.Width, _preFxBitmap.Height);
        }
        else
        {
            SetLocks(_heightLock, _widthLock);
            RebuildImage(_preFxBitmap.Height, _preFxBitmap.Width);
        }

        ShowSize();
    }

    private void CropImage()
    {
        var region = ImagePreview.SelectionRegion;
        if (_rawBitmap is null || _preFxBitmap is null || region.Width < 1 || region.Height < 1) return;

        int width = _preFxBitmap.Width, height = _preFxBitmap.Height;
        var x = Math.Clamp((int)Math.Round(region.X), 0, width - 1);
        var y = Math.Clamp((int)Math.Round(region.Y), 0, height - 1);
        var area = new PixelRect(x, y, Math.Clamp((int)Math.Round(region.Width), 1, width - x),
            Math.Clamp((int)Math.Round(region.Height), 1, height - y));

        // The same area in the opened image, so that no quality is lost when the size is changed later.
        double scaleX = (double)_rawBitmap.Width / width, scaleY = (double)_rawBitmap.Height / height;
        var left = Math.Clamp((int)Math.Round(area.X * scaleX), 0, _rawBitmap.Width - 1);
        var top = Math.Clamp((int)Math.Round(area.Y * scaleY), 0, _rawBitmap.Height - 1);
        var rawArea = new PixelRect(left, top, Math.Clamp((int)Math.Round(area.Width * scaleX), 1, _rawBitmap.Width - left),
            Math.Clamp((int)Math.Round(area.Height * scaleY), 1, _rawBitmap.Height - top));

        RememberStep();
        _rawBitmap = EditLayer.Crop(_rawBitmap, rawArea);
        _edits = _edits?.Resize(width, height).Crop(area);
        SetLocks(0, 0);
        RebuildImage(area.Width, area.Height);
        ShowSize();
        SelectTool(EditTool.Move);
    }

    private void EraseSpecks()
    {
        if (_processedBitmap is null) return;
        var pixels = EditLayer.Pixels(_processedBitmap).ToArray();
        var seen = new bool[pixels.Length];
        var specks = new List<int>();
        for (var i = 0; i < pixels.Length; i++)
        {
            if (seen[i] || !IsDrawn(pixels[i])) continue;
            var piece = EditLayer.FindPiece(pixels, _processedBitmap.Width, _processedBitmap.Height, i, seen);
            if (piece.Count <= (int)ToolSize.Value) specks.AddRange(piece);
        }

        ErasePixels(specks);
    }

    private void ErasePiece(Point at)
    {
        if (_processedBitmap is null) return;
        var start = (int)at.Y * _processedBitmap.Width + (int)at.X;
        var pixels = EditLayer.Pixels(_processedBitmap);
        if (!IsDrawn(pixels[start])) return;
        ErasePixels(EditLayer.FindPiece(pixels, _processedBitmap.Width, _processedBitmap.Height, start, new bool[pixels.Length]));
    }

    private void ErasePixels(List<int> pixels)
    {
        if (pixels.Count == 0 || _processedBitmap is null) return;
        RememberStep();
        EditableLayer(_processedBitmap).Erase(pixels);
        ShowImage();
    }

    private bool IsDrawn(uint pixel)
    {
        return _palette is null ? (pixel & 0xFF) < 127 : pixel != 0;
    }

    // Tools

    private void SelectTool(EditTool tool)
    {
        StopPlay();
        FinishRotation();
        if (_rawBitmap is null) tool = EditTool.Move;
        _tool = tool;
        _lastPoint = _lastPainted = null;
        ImagePreview.SelectNone();
        // The middle button always moves the image.
        ImagePreview.PanWithMouseButtons = tool == EditTool.Move
            ? AdvancedImageBox.MouseButtons.LeftButton | AdvancedImageBox.MouseButtons.MiddleButton
            : AdvancedImageBox.MouseButtons.MiddleButton;
        // A long explanation would cover what is being edited.
        ToolTip.SetServiceEnabled(ImagePreview, tool == EditTool.Move);
        ImagePreview.Cursor = tool == EditTool.Move ? Cursor.Default : new Cursor(StandardCursorType.Cross);
        BrushCursor.IsVisible = false;
        ShowTool();
    }

    private void ShowTool()
    {
        var buttons = new Dictionary<EditTool, Button>
        {
            { EditTool.Move, ToolMove }, { EditTool.Eraser, ToolEraser }, { EditTool.Pencil, ToolPencil },
            { EditTool.PieceEraser, ToolPiece }, { EditTool.Crop, ToolCrop },
            { EditTool.Rotate, ToolRotate }
        };
        foreach (var (tool, button) in buttons) button.Classes.Set("Selected", tool == _tool);

        var hasImage = _rawBitmap is not null;
        foreach (var button in buttons.Values.Concat(new[] { ToolRotateLeft, ToolRotateRight, ToolMirror, ToolFlip }))
            button.IsEnabled = hasImage;
        ToolPiece.IsEnabled = _processedBitmap is not null;
        ToolArea.IsEnabled = hasImage;
        ToolUndo.IsEnabled = _undo.Count > 0;
        ToolRedo.IsEnabled = _redo.Count > 0;

        var size = (int)ToolSize.Value;
        ToolOptions.IsVisible = _tool != EditTool.Move;
        ToolSize.IsVisible = ToolSizeLabel.IsVisible = _tool is not (EditTool.Crop or EditTool.Rotate);
        RotateOptions.IsVisible = _tool == EditTool.Rotate;
        ToolSizeLabel.Content = Loc.Get(_tool == EditTool.PieceEraser ? "SpeckSize" : "BrushSize", size);
        SpecksButton.IsVisible = _tool == EditTool.PieceEraser;
        CropApply.IsVisible = CropCancel.IsVisible = _tool == EditTool.Crop;
        CropApply.IsEnabled = ImagePreview.SelectionRegion is { Width: >= 1, Height: >= 1 };
    }

    private Point ToImage(PointerEventArgs e)
    {
        return ImagePreview.PointToImage(e.GetPosition(ImagePreview), false);
    }

    private void EditorOnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_tool == EditTool.Move || VisibleBitmap is not { } visible) return;
        if (!e.GetCurrentPoint(ImagePreview).Properties.IsLeftButtonPressed || _lastPoint is not null) return;

        var point = ToImage(e);
        var isInside = point is { X: >= 0, Y: >= 0 } && point.X < visible.Width && point.Y < visible.Height;
        // The scroll bars are a part of the image box and must keep working.
        if (e.Source is Visual source && source.FindAncestorOfType<ScrollBar>(true) is not null) return;
        e.Handled = true;

        if (_tool == EditTool.PieceEraser)
        {
            if (isInside) ErasePiece(point);
            return;
        }

        e.Pointer.Capture(ImagePreview);
        _lastPoint = point;
        if (_tool == EditTool.Rotate)
        {
            StartRotating(e);
            return;
        }

        if (_tool == EditTool.Crop)
        {
            _cropStart = Inside(point, visible);
            ImagePreview.SelectNone();
            ShowTool();
            return;
        }

        RememberStep();
        EditableLayer(visible);
        if (e.KeyModifiers.HasFlag(KeyModifiers.Shift) && _lastPainted is { } last) _lastPoint = last;
        PaintTo(point);
    }

    private void EditorOnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_tool == EditTool.Move || VisibleBitmap is not { } visible) return;
        ShowBrushCursor(e.GetPosition(BrushLayer));
        if (_lastPoint is null) return;
        e.Handled = true;

        if (_tool == EditTool.Rotate)
        {
            RotateTo(e);
            return;
        }

        if (_tool == EditTool.Crop)
        {
            ImagePreview.SelectionRegion = new Rect(_cropStart, Inside(ToImage(e), visible)).Normalize();
            ShowTool();
            return;
        }

        PaintTo(ToImage(e));
    }

    private void EditorOnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_lastPoint is null || e.InitialPressMouseButton != MouseButton.Left) return;
        _lastPoint = null;
        e.Pointer.Capture(null);
        e.Handled = true;
        ShowTool();
        if (_tool is not (EditTool.Crop or EditTool.Rotate)) UpdateEstimate();
    }

    private static Point Inside(Point point, SKBitmap image)
    {
        return new Point(Math.Round(Math.Clamp(point.X, 0, image.Width)), Math.Round(Math.Clamp(point.Y, 0, image.Height)));
    }

    private void PaintTo(Point point)
    {
        if (_edits is null || _lastPoint is not { } last) return;
        ShowArea(_edits.Paint(last, point, (int)ToolSize.Value, _tool == EditTool.Eraser ? EditLayer.Erased : PencilColor));
        _lastPoint = _lastPainted = point;
    }

    private void ShowBrushCursor(Point at)
    {
        BrushCursor.IsVisible = _tool is EditTool.Eraser or EditTool.Pencil;
        BrushCursor.Width = BrushCursor.Height = Math.Max(3, ToolSize.Value * ImagePreview.ZoomFactor);
        Canvas.SetLeft(BrushCursor, at.X - BrushCursor.Width / 2);
        Canvas.SetTop(BrushCursor, at.Y - BrushCursor.Height / 2);
    }
}
