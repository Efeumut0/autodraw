using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using SkiaSharp;

namespace Autodraw;

// Getting images from elsewhere, fitting them, and showing how they will be drawn.
public partial class MainWindow
{
    private TextPrompt? _textPrompt;
    private bool _downloading;

    // The rehearsal
    private DispatcherTimer? _playTimer;
    private uint[] _playPixels = Array.Empty<uint>();

    private void SetUpTools()
    {
        ToolText.Click += (_, _) => OpenTextPrompt();
        ToolArea.Click += (_, _) => PickArea();
        ToolPlay.Click += (_, _) => TogglePlay();
        FitTimeButton.Click += (_, _) => FitTime(Utils.ParseNumber(TimeLimitText.Text, 1, 86_400, 60));
        BindNumber(TimeLimitText, 1, 86_400, 60, _ => { }, 5);
    }

    private void OpenTextPrompt()
    {
        if (_textPrompt is null)
        {
            _textPrompt = new TextPrompt();
            _textPrompt.Closed += (_, _) => _textPrompt = null;
            _textPrompt.Show(this);
        }

        _textPrompt.Activate();
    }

    /// <summary>Opens an image from a web address.</summary>
    private async Task ImportAddress(string address)
    {
        if (_downloading) return;
        _downloading = true;
        try
        {
            ImportImage(null, await ImageTools.Download(address));
        }
        catch (Exception ex)
        {
            Utils.Log(ex);
            ShowError(Loc.Get("ErrorDownload"));
        }
        finally
        {
            _downloading = false;
        }
    }

    // Canvas area

    private void PickArea()
    {
        if (_rawBitmap is null || Drawing.IsDrawing || _preview is not null || AreaPicker.IsOpen) return;
        // The canvas can be behind this window.
        WindowState = WindowState.Minimized;
        AreaPicker.Start(this, area =>
        {
            WindowState = WindowState.Normal;
            Activate();
            if (area is { } canvas) FitToArea(canvas);
        });
    }

    /// <summary>Makes the image as large as the canvas allows, and lets the preview open in the middle of it.</summary>
    private void FitToArea(PixelRect area)
    {
        if (_rawBitmap is null) return;
        SetLocks(0, 0);
        if (UnlockAspectRatioCheckBox.IsChecked == true)
        {
            ResizeImage(area.Width, area.Height);
        }
        else
        {
            var scale = Math.Min((double)area.Width / _rawBitmap.Width, (double)area.Height / _rawBitmap.Height);
            // Rounded down, so that nothing is drawn outside.
            ResizeImage(Math.Max(1, Math.Floor(_rawBitmap.Width * scale + 0.001)), Math.Max(1, Math.Floor(_rawBitmap.Height * scale + 0.001)));
        }

        ShowSize();
        Drawing.LastPos = new Vector2(area.X + (area.Width - _preFxBitmap!.Width) / 2, area.Y + (area.Height - _preFxBitmap.Height) / 2);
        if (_processedBitmap is null) ProcessButtonOnClick(null, new Avalonia.Interactivity.RoutedEventArgs());
    }

    // Time limit

    /// <summary>Makes the image smaller until it can be drawn in this time.</summary>
    private async void FitTime(int seconds)
    {
        if (_rawBitmap is null || _preFxBitmap is null || _processedBitmap is null || !FitTimeButton.IsEnabled) return;
        FitTimeButton.IsEnabled = false;
        try
        {
            // Copies, because everything can be changed while this is calculated.
            using var raw = _rawBitmap.Copy();
            var edits = _edits?.Clone();
            var look = CurrentLook();
            var options = CreatePlanOptions();
            var actions = _actionStack.ToArray();
            var speed = DrawSpeed.Current;
            int width = _preFxBitmap.Width, height = _preFxBitmap.Height;
            var version = _estimateVersion;

            PixelSize At(int newWidth)
            {
                return new PixelSize(newWidth, Math.Max(1, (int)Math.Round((double)height * newWidth / width)));
            }

            bool Fits(int newWidth)
            {
                var size = At(newWidth);
                using var resized = raw.Resize(new SKSizeI(size.Width, size.Height), SKFilterQuality.High);
                using var filtered = look.Apply(resized);
                using var result = filtered.Copy();
                edits?.Resize(size.Width, size.Height).Apply(filtered, result, new PixelRect(0, 0, size.Width, size.Height),
                    look.Erased, look.Pencil(true));
                return DrawTimer.Total(DrawPlan.Create(result, options), speed, actions, options.Repair) <= seconds * 1000d;
            }

            var best = await Task.Run(() =>
            {
                if (Fits(width)) return width;
                int fits = 0, tooLong = width;
                while (tooLong - fits > Math.Max(1, width / 200))
                {
                    var middle = (fits + tooLong) / 2;
                    if (Fits(middle)) fits = middle;
                    else tooLong = middle;
                }

                return fits;
            });

            if (version != _estimateVersion) return;
            if (best < Math.Min(width, 16))
            {
                ShowError(Loc.Get("ErrorTimeLimit"));
                return;
            }

            if (best == width) return;
            SetLocks(0, 0);
            var size = At(best);
            ResizeImage(size.Width, size.Height);
            ShowSize();
        }
        finally
        {
            FitTimeButton.IsEnabled = true;
        }
    }

    // Rehearsal

    private void TogglePlay()
    {
        if (_playTimer is not null)
        {
            StopPlay();
            return;
        }

        if (_estimatedPlan is not { Strokes.Count: > 0 } plan || _processedBitmap is null || _displayedBitmap is null) return;
        SelectTool(EditTool.Move);
        int width = _processedBitmap.Width, height = _processedBitmap.Height;
        _playPixels = new uint[width * height];
        Array.Fill(_playPixels, _palette is null ? EditLayer.White : CanvasColor);
        ShowPlayed(new PixelRect(0, 0, width, height), width);

        var left = plan.RemainingTime(DrawSpeed.Current);
        var length = Math.Clamp(left[0] / 5000, 3, 15);
        int stroke = 0, point = 0;
        var clock = Stopwatch.StartNew();
        _playTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _playTimer.Tick += (_, _) =>
        {
            var now = left[0] * Math.Min(1, clock.Elapsed.TotalSeconds / length);
            int minX = width, minY = height, maxX = -1, maxY = -1;
            while (stroke < plan.Strokes.Count && left[0] - left[stroke] <= now)
            {
                var points = plan.Strokes[stroke];
                var time = left[stroke] - left[stroke + 1];
                var share = time <= 0 ? 1 : Math.Min(1, (now - left[0] + left[stroke]) / time);
                var until = (int)Math.Ceiling(points.Count * share);
                for (; point < until; point++)
                {
                    var area = Draw(points[point], point > 0 ? points[point - 1] : null, plan.Tools[stroke] is { Hex.Length: 6 } tool && _palette is not null
                        ? 0xFF000000 | AdvancedSettings.ParseHex(tool.Hex).GetValueOrDefault()
                        : EditLayer.Black);
                    if (area.Width <= 0) continue;
                    (minX, minY) = (Math.Min(minX, area.X), Math.Min(minY, area.Y));
                    (maxX, maxY) = (Math.Max(maxX, area.Right - 1), Math.Max(maxY, area.Bottom - 1));
                }

                if (point < points.Count) break;
                stroke++;
                point = 0;
            }

            if (maxX >= 0) ShowPlayed(new PixelRect(minX, minY, maxX - minX + 1, maxY - minY + 1), width);
            // Leave the finished picture for a moment.
            if (clock.Elapsed.TotalSeconds > length + 1) StopPlay();
        };
        _playTimer.Start();
        ToolPlay.Classes.Set("Selected", true);

        PixelRect Draw(PathPoint at, PathPoint? from, uint color)
        {
            if (at.Step == PathStep.Fill)
            {
                var start = Math.Clamp(at.Y, 0, height - 1) * width + Math.Clamp(at.X, 0, width - 1);
                if (_playPixels[start] == color) return default;
                Flood(start, color, width, height);
                return new PixelRect(0, 0, width, height);
            }

            var area = Dot(at, color);
            if (from is not { } last || at.Step == PathStep.Jump) return area;
            // Points can be left out where the game connects them.
            var steps = Math.Max(Math.Abs(at.X - last.X), Math.Abs(at.Y - last.Y)) / plan.Step;
            for (var i = 0; i < steps; i++)
                area = Join(area, Dot(new PathPoint(last.X + (at.X - last.X) * i / steps, last.Y + (at.Y - last.Y) * i / steps, at.Step), color));
            return area;
        }

        PixelRect Join(PixelRect a, PixelRect b)
        {
            return a.Width <= 0 ? b : b.Width <= 0 ? a : a.Union(b);
        }

        PixelRect Dot(PathPoint at, uint color)
        {
            int x = Math.Max(0, at.X - plan.Step / 2), y = Math.Max(0, at.Y - plan.Step / 2);
            int right = Math.Min(width, at.X - plan.Step / 2 + plan.Step), bottom = Math.Min(height, at.Y - plan.Step / 2 + plan.Step);
            for (var py = y; py < bottom; py++)
            for (var px = x; px < right; px++)
                _playPixels[py * width + px] = color;
            return new PixelRect(x, y, Math.Max(0, right - x), Math.Max(0, bottom - y));
        }
    }

    private void Flood(int start, uint color, int width, int height)
    {
        var old = _playPixels[start];
        var open = new Stack<int>();
        open.Push(start);
        _playPixels[start] = color;

        void Visit(int cell)
        {
            if (_playPixels[cell] != old) return;
            _playPixels[cell] = color;
            open.Push(cell);
        }

        while (open.TryPop(out var cell))
        {
            var x = cell % width;
            if (x > 0) Visit(cell - 1);
            if (x < width - 1) Visit(cell + 1);
            if (cell >= width) Visit(cell - width);
            if (cell < _playPixels.Length - width) Visit(cell + width);
        }
    }

    private void ShowPlayed(PixelRect area, int width)
    {
        CopyToScreen(_playPixels, width, area, 0);
        ImagePreview.TriggerRender();
    }

    /// <summary>Ends the rehearsal and shows the image again.</summary>
    private void StopPlay()
    {
        if (_playTimer is null) return;
        _playTimer.Stop();
        _playTimer = null;
        _playPixels = Array.Empty<uint>();
        ToolPlay.Classes.Set("Selected", false);
        if (VisibleBitmap is { } visible) ShowArea(new PixelRect(0, 0, visible.Width, visible.Height));
    }

    private unsafe void CopyToScreen(ReadOnlySpan<uint> pixels, int width, PixelRect area, uint canvas)
    {
        using var screen = _displayedBitmap!.Lock();
        for (var y = area.Y; y < area.Bottom; y++)
        {
            var row = new Span<uint>((byte*)screen.Address + y * screen.RowBytes, width).Slice(area.X, area.Width);
            pixels.Slice(y * width + area.X, area.Width).CopyTo(row);
            if (canvas != 0) row.Replace(0u, canvas);
        }
    }

    // How the image is turned into what is drawn

    /// <summary>Everything that decides how an image is processed. Does not change, so it can be used in the background.</summary>
    private record Look(ImageProcessing.Filters Filters, List<PaletteColor>? Palette, uint? Background, bool Dither)
    {
        public uint Erased => Palette is null ? EditLayer.White : 0;

        public SKBitmap Apply(SKBitmap image)
        {
            var result = Process(image);
            if (Filters.HandDrawn == 0) return result;
            using (result) return HandDrawn.Bend(result, Filters.HandDrawn, Palette is null);
        }

        private SKBitmap Process(SKBitmap image)
        {
            if (Palette is null) return ImageProcessing.Process(image, Filters);
            return Dither
                ? ImageTools.Dither(image, Palette, Background, Filters.AlphaThreshold)
                : ImageProcessing.ProcessColors(image, Palette, Background, Filters.AlphaThreshold);
        }

        /// <summary>Turns the colour of the pencil into one that the processed image can contain.</summary>
        public Func<uint, uint> Pencil(bool processed)
        {
            if (!processed) return color => color;
            if (Palette is null) return _ => EditLayer.Black;
            var drawn = Palette.Where(color => !color.Skip).ToList();
            return drawn.Count == 0 ? _ => 0 : ImageProcessing.ClosestColor(drawn);
        }
    }

    private Look CurrentLook()
    {
        return new Look(GetSelectFilters().Copy(), _palette, PaletteBackground, _advanced.Dither);
    }

    private uint CanvasColor => 0xFF000000 | AdvancedSettings.ParseHex(_advanced.Background).GetValueOrDefault();
}
