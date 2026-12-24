using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace Autodraw;

// The Advanced tab, and the estimated time.
public partial class MainWindow
{
    private AdvancedSettings _advanced = new();

    /// <summary>The colours that the processed image consists of. Null if it is black and white.</summary>
    private List<PaletteColor>? _palette;

    /// <summary>The colour that the pencil draws with. Only used with a palette.</summary>
    private PaletteColor? _pencil;

    private bool _loadingAdvanced;
    private DispatcherTimer? _advancedTimer;

    private DrawPlan? _estimatedPlan;
    private int _estimateVersion;

    private bool AdvancedEnabled => AdvancedCheckbox.IsChecked == true;
    private bool UsesColors => AdvancedEnabled && _advanced.UseColors;
    private uint? PaletteBackground => _advanced.SkipBackground ? AdvancedSettings.ParseHex(_advanced.Background) : null;
    private uint PencilColor => _palette is null || _pencil is null
        ? EditLayer.Black
        : 0xFF000000 | AdvancedSettings.ParseHex(_pencil.Hex).GetValueOrDefault();

    private void SetUpAdvanced()
    {
        // The switch itself is never saved, it is off every time the app starts.
        AdvancedCheckbox.IsCheckedChanged += (_, _) =>
        {
            ScreenPicker.Stop();
            AdvancedPanel.IsEnabled = AdvancedEnabled;
            AdvancedPanel.Opacity = AdvancedEnabled ? 1 : 0.5;
            ApplyAdvanced();
        };

        _advancedTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        _advancedTimer.Tick += (_, _) => ApplyAdvanced();

        UseColorsCheckbox.IsCheckedChanged += (_, _) => ChangeAdvanced(() => _advanced.UseColors = UseColorsCheckbox.IsChecked == true);
        SkipBackgroundCheckbox.IsCheckedChanged += (_, _) =>
            ChangeAdvanced(() => _advanced.SkipBackground = SkipBackgroundCheckbox.IsChecked == true);
        UseBucketCheckbox.IsCheckedChanged += (_, _) => ChangeAdvanced(() => _advanced.UseBucket = UseBucketCheckbox.IsChecked == true);
        BindHex(BackgroundHex, () => _advanced.Background, value => _advanced.Background = value, BackgroundSwatch);

        BindNumber(ToolDelayText, 0, 10_000, AdvancedSettings.DefaultToolDelay, value => ChangeAdvanced(() => _advanced.ToolDelay = value));
        BindNumber(BrushSizeText, 1, 100, 1, value => ChangeAdvanced(() => _advanced.BrushSize = value));
        BindNumber(FillAreaText, 10, 1_000_000, AdvancedSettings.DefaultFillArea, value => ChangeAdvanced(() => _advanced.FillArea = value));

        AddColorsButton.Click += (_, _) =>
        {
            if (ScreenPicker.IsActive)
            {
                ScreenPicker.Stop();
                return;
            }

            AddColorsButton.Content = Loc.Get("PickDone");
            ScreenPicker.Start(Loc.Get("PickColorsHint"), false, (position, color) =>
            {
                if (_advanced.Palette.Any(old => old.Hex == color)) return;
                ChangeAdvanced(() => _advanced.Palette.Add(new PaletteColor
                    { Hex = color ?? "000000", Position = ScreenPoint.From(position) }));
                ShowPalette();
            }, () =>
            {
                AddColorsButton.Content = Loc.Get("AddColors");
                Activate();
            });
        };
        AddManualButton.Click += (_, _) =>
        {
            ChangeAdvanced(() => _advanced.Palette.Add(new PaletteColor()));
            ShowPalette();
        };
        ClearPaletteButton.Click += (_, _) =>
        {
            ChangeAdvanced(() => _advanced.Palette.Clear());
            ShowPalette();
        };

        PickBackgroundButton.Click += (_, _) => PickOnce("PickBackgroundHint", (_, color) =>
        {
            if (color is not null) BackgroundHex.Text = color;
        });
        PickBrushButton.Click += (_, _) => PickOnce("PickBrushHint", (position, _) =>
        {
            ChangeAdvanced(() => _advanced.Brush = ScreenPoint.From(position));
            ShowPalette();
        });
        PickBucketButton.Click += (_, _) => PickOnce("PickBucketHint", (position, _) =>
        {
            ChangeAdvanced(() => _advanced.Bucket = ScreenPoint.From(position));
            ShowPalette();
        });

        LoadAdvanced(AdvancedSettings.Load(Config.GetEntry("advanced")));
    }

    private void PickOnce(string hintKey, Action<Vector2, string?> picked)
    {
        ScreenPicker.Start(Loc.Get(hintKey), true, picked, () => Activate());
    }

    private void LoadAdvanced(AdvancedSettings settings)
    {
        ScreenPicker.Stop();
        _loadingAdvanced = true;
        _advanced = settings;
        UseColorsCheckbox.IsChecked = settings.UseColors;
        SkipBackgroundCheckbox.IsChecked = settings.SkipBackground;
        BackgroundHex.Text = settings.Background;
        ToolDelayText.Text = settings.ToolDelay.ToString();
        BrushSizeText.Text = settings.BrushSize.ToString();
        UseBucketCheckbox.IsChecked = settings.UseBucket;
        FillAreaText.Text = settings.FillArea.ToString();
        _loadingAdvanced = false;
        ShowPalette();
        ChangeAdvanced(() => { });
    }

    private void ChangeAdvanced(Action change)
    {
        // While loading, the boxes only show the values that were just set.
        if (_loadingAdvanced) return;
        change();
        _advancedTimer?.Stop();
        _advancedTimer?.Start();
    }

    /// <summary>Saves the values, and shows what they do to the image if it was processed already.</summary>
    private void ApplyAdvanced()
    {
        _advancedTimer?.Stop();
        Config.SetEntry("advanced", _advanced.Serialize());
        if (_processedBitmap is not null && (UsesColors || _palette is not null)) ProcessImage();
        else UpdateEstimate();
    }

    private void BindHex(TextBox box, Func<string> get, Action<string> set, Border swatch)
    {
        void ShowSwatch()
        {
            swatch.Background = new SolidColorBrush(0xFF000000 | AdvancedSettings.ParseHex(get()).GetValueOrDefault());
        }

        box.Text = get();
        ShowSwatch();
        box.TextChanged += (_, _) =>
        {
            // Unfinished input is ignored, the last complete colour stays.
            if (AdvancedSettings.ParseHex(box.Text) is not { } color) return;
            var hex = $"{color:X6}";
            if (hex != get()) ChangeAdvanced(() => set(hex));
            ShowSwatch();
        };
        box.LostFocus += (_, _) => box.Text = get();
    }

    private static string PositionText(ScreenPoint? position)
    {
        return position is null ? Loc.Get("NoPosition") : $"{position.X:0}, {position.Y:0}";
    }

    /// <summary>Builds the list of colours again.</summary>
    private void ShowPalette()
    {
        if (_pencil is not null && !_advanced.Palette.Contains(_pencil)) _pencil = null;
        AddColorsButton.Content = Loc.Get(ScreenPicker.IsActive ? "PickDone" : "AddColors");
        BrushPosition.Content = PositionText(_advanced.Brush);
        BucketPosition.Content = PositionText(_advanced.Bucket);
        BackgroundSwatch.Background = new SolidColorBrush(0xFF000000 | AdvancedSettings.ParseHex(_advanced.Background).GetValueOrDefault());

        PaletteList.Children.Clear();
        foreach (var color in _advanced.Palette)
        {
            var swatch = new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(3) };
            var pencil = new Button
            {
                Content = swatch, Padding = new Thickness(2), CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(1), Background = Brushes.Transparent,
                BorderBrush = color == _pencil ? Brushes.White : Brushes.Transparent
            };
            pencil.Click += (_, _) =>
            {
                _pencil = color;
                ShowPalette();
            };

            var hex = new TextBox { Width = 72, FontSize = 12, CornerRadius = new CornerRadius(2) };
            BindHex(hex, () => color.Hex, value => color.Hex = value, swatch);

            var position = new Button
            {
                Content = PositionText(color.Position), Width = 92, FontSize = 12, Padding = new Thickness(4, 2),
                CornerRadius = new CornerRadius(2), HorizontalContentAlignment = HorizontalAlignment.Center
            };
            position.Click += (_, _) => PickOnce("PickPositionHint", (at, _) =>
            {
                ChangeAdvanced(() => color.Position = ScreenPoint.From(at));
                ShowPalette();
            });

            var remove = new Button
            {
                Content = "×", Width = 24, Padding = new Thickness(0, 1), CornerRadius = new CornerRadius(2),
                HorizontalContentAlignment = HorizontalAlignment.Center
            };
            remove.Click += (_, _) =>
            {
                ChangeAdvanced(() => _advanced.Palette.Remove(color));
                ShowPalette();
            };

            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
            foreach (var (control, tip) in new (Control, string)[]
                     {
                         (pencil, "Tip_PaletteSwatch"), (hex, "Tip_PaletteHex"), (position, "Tip_PalettePosition"),
                         (remove, "Tip_PaletteRemove")
                     })
            {
                ToolTip.SetTip(control, Loc.Get(tip));
                ToolTip.SetShowOnDisabled(control, true);
                row.Children.Add(control);
            }

            PaletteList.Children.Add(row);
        }
    }

    /// <summary>Returns a message if a position is needed for drawing that the user has not picked yet.</summary>
    private string? MissingPosition()
    {
        if (!AdvancedEnabled) return null;
        if (_advanced.UseBucket && (_advanced.Brush is null || _advanced.Bucket is null)) return Loc.Get("ErrorBucketPosition");
        // A single colour can be selected by hand before drawing.
        if (_palette is not { Count: > 1 }) return null;
        var missing = _palette.Where(color => color.Position is null).Select(color => "#" + color.Hex).ToList();
        return missing.Count == 0 ? null : Loc.Get("ErrorColorPosition", string.Join(", ", missing));
    }

    private PlanOptions CreatePlanOptions()
    {
        var bucket = AdvancedEnabled && _advanced.UseBucket;
        return new PlanOptions
        {
            Algorithm = (byte)Math.Max(0, AlgorithmSelection.SelectedIndex),
            NoRetrace = Drawing.NoRescan,
            // Copies, because the settings can be changed while drawing.
            Palette = _palette?.Select(color => new PaletteColor { Hex = color.Hex, Position = color.Position }).ToList(),
            BrushSize = AdvancedEnabled ? _advanced.BrushSize : 1,
            ToolDelay = _advanced.ToolDelay,
            Brush = bucket ? _advanced.Brush?.ToVector() : null,
            Bucket = bucket ? _advanced.Bucket?.ToVector() : null,
            FillArea = _advanced.FillArea
        };
    }

    // Estimated time

    /// <summary>Plans the drawing in the background to find out how long it takes.</summary>
    private async void UpdateEstimate()
    {
        var version = ++_estimateVersion;
        _estimatedPlan = null;
        ShowEstimate();
        if (_processedBitmap is null) return;

        // Wait until nothing changed for a moment, for example while typing.
        await Task.Delay(250);
        if (version != _estimateVersion || _processedBitmap is null) return;

        using var image = _processedBitmap.Copy();
        var options = CreatePlanOptions();
        var plan = await Task.Run(() => DrawPlan.Create(image, options, () => version != _estimateVersion));
        if (version != _estimateVersion) return;
        _estimatedPlan = plan;
        ShowEstimate();
    }

    /// <summary>Shows the time for the last plan. Fast enough for changes that only affect the speed.</summary>
    private void ShowEstimate()
    {
        EstimateBox.IsVisible = _processedBitmap is not null;
        if (_estimatedPlan is not { } plan)
        {
            EstimateLabel.Content = Loc.Get("EstimateWorking");
            return;
        }

        var time = plan.RemainingTime(Drawing.Interval, Drawing.ClickDelay, Drawing.FreeDraw2)[0] +
                   _actionStack.Sum(action => (double)action.Delay);
        EstimateLabel.Content = Loc.Get("Estimate", Loc.Duration(time), plan.Strokes.Count);
    }
}
