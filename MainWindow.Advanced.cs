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

        BindNumber(ToolDelayText, 0, 10_000, AdvancedSettings.DefaultToolDelay, value => ChangeAdvanced(() => _advanced.ToolDelay = value), 10);
        BindNumber(BrushSizeText, 1, 100, 1, value => ChangeAdvanced(() => _advanced.BrushSize = value));
        BindNumber(FillAreaText, 10, 1_000_000, AdvancedSettings.DefaultFillArea, value => ChangeAdvanced(() => _advanced.FillArea = value), 50);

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

        FindKoleativeButton.Click += (_, _) => FindKoleativeColors();
        ExtractColorsButton.Click += (_, _) => ExtractColors();
        PickGridButton.Click += (_, _) => PickGrid();
        BindNumber(ColorCountText, 1, 64, AdvancedSettings.DefaultColorCount, value => ChangeAdvanced(() => _advanced.ColorCount = value));
        BindNumber(GridColumnsText, 1, 50, 9, value => ChangeAdvanced(() => _advanced.GridColumns = value));
        BindNumber(GridRowsText, 1, 50, 2, value => ChangeAdvanced(() => _advanced.GridRows = value));
        DitherColorsCheckbox.IsCheckedChanged += (_, _) => ChangeAdvanced(() => _advanced.Dither = DitherColorsCheckbox.IsChecked == true);
        RepairCheckbox.IsCheckedChanged += (_, _) => ChangeAdvanced(() => _advanced.Repair = RepairCheckbox.IsChecked == true);
        ColorOrderSelection.SelectionChanged += (_, _) =>
        {
            if (ColorOrderSelection.SelectedIndex >= 0)
                ChangeAdvanced(() => _advanced.Order = (ColorOrder)ColorOrderSelection.SelectedIndex);
        };

        TypeHexCheckbox.IsCheckedChanged += (_, _) =>
        {
            ChangeAdvanced(() => _advanced.TypeHex = TypeHexCheckbox.IsChecked == true);
            ShowPalette();
        };
        PickHexBoxButton.Click += (_, _) => PickOnce("PickHexBoxHint", (position, _) => SetPoint(() => _advanced.HexBox = ScreenPoint.From(position)));
        PickHexOpenButton.Click += (_, _) => PickOnce("PickHexOpenHint", (position, _) => SetPoint(() => _advanced.HexOpen = ScreenPoint.From(position)));
        PickHexCloseButton.Click += (_, _) => PickOnce("PickHexCloseHint", (position, _) => SetPoint(() => _advanced.HexClose = ScreenPoint.From(position)));
        ClearHexButton.Click += (_, _) => SetPoint(() => _advanced.HexOpen = _advanced.HexClose = null);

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

    /// <summary>Reads the palette of the game Koleative from the screen, without any clicks.</summary>
    private async void FindKoleativeColors()
    {
        ScreenPicker.Stop();
        FindKoleativeButton.IsEnabled = false;
        // This window can cover the game.
        WindowState = WindowState.Minimized;
        await Task.Delay(500);
        var places = await Koleative.FindOnScreen(Screens);
        WindowState = WindowState.Normal;
        Activate();
        FindKoleativeButton.IsEnabled = true;
        if (places.Count == 0)
        {
            ShowError(Loc.Get("ErrorKoleativePanel"));
            return;
        }

        var skipped = _advanced.Palette.Where(color => color.Skip).Select(color => color.Hex).ToHashSet();
        ChangeAdvanced(() =>
        {
            _advanced.UseColors = true;
            // The game has a palette to click on, but no paint bucket.
            _advanced.TypeHex = _advanced.UseBucket = false;
            _advanced.Palette = Koleative.Colors.Where(places.ContainsKey).Select(hex => new PaletteColor
                { Hex = hex, Position = ScreenPoint.From(places[hex]), Skip = skipped.Contains(hex) }).ToList();
        });
        LoadAdvanced(_advanced);
        AdvancedCheckbox.IsChecked = true;
        KoleativeStatus.Text = Loc.Get("KoleativeFound", places.Count, Koleative.Colors.Length);
    }

    private void SetPoint(Action change)
    {
        ChangeAdvanced(change);
        ShowPalette();
    }

    /// <summary>Replaces the palette with the colours of the image. Only useful if the game accepts any colour.</summary>
    private void ExtractColors()
    {
        if (_preFxBitmap is null)
        {
            ShowError(Loc.Get("ErrorNoImage"));
            return;
        }

        var found = ImageTools.FindColors(_preFxBitmap, _advanced.ColorCount, PaletteBackground);
        SetPoint(() => _advanced.Palette = found.Select(hex => new PaletteColor { Hex = hex }).ToList());
    }

    /// <summary>Adds all colours between the first and the last one, which are the two that the user clicks.</summary>
    private void PickGrid()
    {
        Vector2? first = null;
        int columns = _advanced.GridColumns, rows = _advanced.GridRows;
        ScreenPicker.Start(Loc.Get("PickGridHint"), false, (position, _) =>
        {
            if (first is not { } start)
            {
                first = position;
                return;
            }

            var added = new List<PaletteColor>();
            for (var row = 0; row < rows; row++)
            for (var column = 0; column < columns; column++)
            {
                var at = new Vector2(
                    start.X + (columns == 1 ? 0 : (position.X - start.X) * column / (columns - 1)),
                    start.Y + (rows == 1 ? 0 : (position.Y - start.Y) * row / (rows - 1)));
                at = new Vector2(MathF.Round(at.X), MathF.Round(at.Y));
                if (Native.ScreenColor(at) is { } hex && _advanced.Palette.Concat(added).All(color => color.Hex != hex))
                    added.Add(new PaletteColor { Hex = hex, Position = ScreenPoint.From(at) });
            }

            SetPoint(() => _advanced.Palette.AddRange(added));
            ScreenPicker.Stop();
        }, () =>
        {
            // The buttons show whether colours are being picked.
            ShowPalette();
            Activate();
        });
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
        ColorCountText.Text = settings.ColorCount.ToString();
        GridColumnsText.Text = settings.GridColumns.ToString();
        GridRowsText.Text = settings.GridRows.ToString();
        DitherColorsCheckbox.IsChecked = settings.Dither;
        RepairCheckbox.IsChecked = settings.Repair;
        ColorOrderSelection.SelectedIndex = (int)settings.Order;
        TypeHexCheckbox.IsChecked = settings.TypeHex;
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
        HexBoxPosition.Content = PositionText(_advanced.HexBox);
        HexOpenPosition.Content = PositionText(_advanced.HexOpen);
        HexClosePosition.Content = PositionText(_advanced.HexClose);
        HexPanel.IsVisible = _advanced.TypeHex;
        var order = ColorOrderSelection.SelectedIndex;
        // Shows the texts in a new language.
        ColorOrderSelection.SelectedIndex = -1;
        ColorOrderSelection.SelectedIndex = order;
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

            // The game does not need the place of a colour that is typed.
            position.IsVisible = !_advanced.TypeHex;
            var use = new CheckBox { IsChecked = !color.Skip, MinWidth = 0, Width = 22, Padding = new Thickness(0) };
            use.IsCheckedChanged += (_, _) => ChangeAdvanced(() => color.Skip = use.IsChecked != true);

            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
            foreach (var (control, tip) in new (Control, string)[]
                     {
                         (use, "Tip_PaletteUse"), (pencil, "Tip_PaletteSwatch"), (hex, "Tip_PaletteHex"), (position, "Tip_PalettePosition"),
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
        var used = _palette?.Where(color => !color.Skip).ToList();
        if (used is not null && _advanced.TypeHex) return _advanced.HexBox is null ? Loc.Get("ErrorHexBox") : null;
        // A single colour can be selected by hand before drawing.
        if (used is not { Count: > 1 }) return null;
        var missing = used.Where(color => color.Position is null).Select(color => "#" + color.Hex).ToList();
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
            Palette = _palette?.Where(color => !color.Skip).Select(color => color.Copy()).ToList(),
            Order = _advanced.Order,
            Entry = AdvancedEnabled && _palette is not null && _advanced.TypeHex && _advanced.HexBox is { } box
                ? new HexEntry(_advanced.HexOpen?.ToVector(), box.ToVector(), _advanced.HexClose?.ToVector())
                : null,
            Repair = AdvancedEnabled && _advanced.Repair,
            BrushSize = AdvancedEnabled ? _advanced.BrushSize : 1,
            ToolDelay = _advanced.ToolDelay,
            Brush = bucket ? _advanced.Brush?.ToVector() : null,
            Bucket = bucket ? _advanced.Bucket?.ToVector() : null,
            FillArea = _advanced.FillArea,
            Spacing = Drawing.Koleative ? Drawing.KoleativeMode.Spacing : 1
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

    /// <summary>The time that the preview shows.</summary>
    public string EstimatedTime { get; private set; } = "...";

    /// <summary>Shows the time for the last plan. Fast enough for changes that only affect the speed.</summary>
    private void ShowEstimate()
    {
        EstimateBox.IsVisible = _processedBitmap is not null;
        ToolPlay.IsEnabled = _estimatedPlan is { Strokes.Count: > 0 };
        if (_estimatedPlan is not { } plan)
        {
            EstimateLabel.Content = Loc.Get("EstimateWorking");
            EstimatedTime = "...";
            _preview?.ShowSize();
            return;
        }

        var time = plan.RemainingTime(Drawing.Interval, Drawing.ClickDelay, Drawing.Mode?.ShortestLine ?? 0)[0] +
                   _actionStack.Sum(action => (double)action.Delay);
        EstimateLabel.Content = Loc.Get("Estimate", Loc.Duration(time), plan.Strokes.Count);
        EstimatedTime = Loc.Duration(time);
        _preview?.ShowSize();
    }
}
