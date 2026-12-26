using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Newtonsoft.Json;
using SharpHook;
using SkiaSharp;

namespace Autodraw;

public class ActionDisp
{
    public required string Text { get; init; }
    public required InputAction BoundAction { get; init; }
}

public partial class MainWindow : Window
{
    private const int MaxImageSize = 4096;

    public static MainWindow? CurrentMainWindow;

    private OpenAIPrompt? _aiPrompt;
    private ActionPrompt? _actionPrompt;
    private DevTest? _devwindow;
    private bool _openingPreview;
    private Preview? _preview;
    private Settings? _settings;

    /// <summary>True while the code itself changes the size boxes.</summary>
    private bool _inChange;

    private readonly DispatcherTimer _sliderTimer;

    // Automation
    public ObservableCollection<ActionDisp> ActionsContext { get; } = new();
    private readonly List<InputAction> _actionStack = new();


    private int _minBlackThreshold;
    private int _maxBlackThreshold;

    private const int DefaultMaximum = 128;

    private int _alphaThresh;

    private int _widthLock;
    private int _heightLock;

    private string? _loadedConfigName;

    public MainWindow()
    {
        DataContext = this;

        InitializeComponent();

        CurrentMainWindow = this;
        _sliderTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
        _sliderTimer.Tick += (_, _) => ApplySlider();

        if (Design.IsDesignMode) return;

        this.AttachDevTools();

        // Taskbar
        CloseAppButton.Click += (_, _) => Close();
        MinimizeAppButton.Click += (_, _) => WindowState = WindowState.Minimized;
        SettingsButton.Click += OpenSettingsOnClick;
        DevButton.Click += (_, _) => OpenDevWindow();
        DevButton.Content = "v" + Utils.Version;
        LanguageButton.Click += (_, _) => Loc.ToggleLanguage();

        // Base
        Closing += (_, _) => Cleanup();
        OpenButton.Click += OpenButtonOnClick;
        ProcessButton.Click += ProcessButtonOnClick;
        RunButton.Click += RunButtonOnClick;
        ContinueButton.Click += ContinueButtonOnClick;
        Drawing.Ended += ShowContinueButton;
        Drawing.Ended += ShowEstimate;
        ShowContinueButton();
        Input.taskHook.KeyReleased += ContinueOnKeyReleased;

        ImageAIGeneration.Click += ImageAIGenerationOnClick;
        ImageExtend.Click += (_, _) => OpenAi(true);
        ImageSaveImage.Click += ImageSaveImageOnClick;
        ImageClearImage.Click += ImageClearImageOnClick;

        SetUpEditor();
        SetUpAdvanced();
        SetUpTools();
        ContinueAfterRestart();

        // Inputs
        SizeSlider.ValueChanged += SizeSliderOnValueChanged;
        WidthInput.TextChanging += (_, _) => SizeInputOnTextChanged(WidthInput);
        HeightInput.TextChanging += (_, _) => SizeInputOnTextChanged(HeightInput);
        PercentageNumber.TextChanging += PercentageNumberOnTextChanged;
        foreach (var box in new[] { WidthInput, HeightInput, PercentageNumber })
            box.LostFocus += (_, _) => ShowSize();
        NumberWheel.Attach(WidthInput, 1, MaxImageSize, 10);
        NumberWheel.Attach(HeightInput, 1, MaxImageSize, 10);
        NumberWheel.Attach(PercentageNumber, 1, 500, 2);

        WidthLock.Click += WidthLockOnClick;
        HeightLock.Click += HeightLockOnClick;

        BindNumber(DrawIntervalElement, 0, 100_000_000, 7500, value =>
        {
            Drawing.Interval = value;
            ShowEstimate();
        }, 500);
        BindNumber(ClickDelayElement, 0, 60_000, 600, value =>
        {
            Drawing.ClickDelay = value;
            ShowEstimate();
        }, 50);
        BindNumber(minBlackThresholdElement, 0, 255, 0, value => _minBlackThreshold = value, 2, ProcessImage);
        BindNumber(maxBlackThresholdElement, 0, 255, DefaultMaximum, value => _maxBlackThreshold = value, 2, ProcessImage);
        BindNumber(AlphaThresholdElement, 0, 255, 127, value => _alphaThresh = value, 2, ProcessImage);

        FreeDrawCheckbox.IsCheckedChanged += (_, _) =>
        {
            Drawing.FreeDraw2 = FreeDrawCheckbox.IsChecked ?? false;
            if (Drawing.FreeDraw2) KoleativeCheckbox.IsChecked = false;
            Open(FreeDrawPanel, Drawing.FreeDraw2);
            ShowEstimate();
        };
        KoleativeCheckbox.IsCheckedChanged += (_, _) =>
        {
            Drawing.Koleative = KoleativeCheckbox.IsChecked ?? false;
            if (Drawing.Koleative) FreeDrawCheckbox.IsChecked = false;
            Open(KoleativePanel, Drawing.Koleative);
            KoleativeColorPanel.IsVisible = Drawing.Koleative;
            UpdateEstimate();
        };
        BindNumber(FreeDrawSplit, 0, 1_000_000, 10_000, value => Drawing.FreeDrawMode.SplitEvery = value, 500);
        BindNumber(FreeDrawTime, 0, 60_000, 1000, value =>
        {
            Drawing.FreeDrawMode.ShortestLine = value;
            ShowEstimate();
        }, 50);
        BindNumber(KoleativeSplit, 0, 1_000_000, 5000, value => Drawing.KoleativeMode.SplitEvery = value, 500);
        BindNumber(KoleativeTime, 0, 60_000, 100, value =>
        {
            Drawing.KoleativeMode.ShortestLine = value;
            ShowEstimate();
        }, 50);
        BindNumber(KoleativeSpacing, 1, 20, 4, value =>
        {
            if (Drawing.KoleativeMode.Spacing == value) return;
            Drawing.KoleativeMode.Spacing = value;
            if (Drawing.Koleative) UpdateEstimate();
        });
        BindNumber(HumanLevelText, 0, 100, 0, value =>
        {
            HumanMouse.Level = value;
            if (Drawing.Koleative) UpdateEstimate();
        }, 5);
        AlgorithmSelection.SelectionChanged += (_, _) => UpdateEstimate();

        var filters = ImageProcessing._currentFilters;
        BindNumber(HorizontalFilterText, 0, MaxImageSize, 0, value => filters.HorizontalLines = value, 1, ProcessImage);
        BindNumber(LineArtText, 0, 100, 0, value => filters.LineArt = value, 2, ProcessImage);
        BindNumber(HandDrawnText, 0, 100, 0, value => filters.HandDrawn = value, 5, ProcessImage);
        BindNumber(VerticalFilterText, 0, MaxImageSize, 0, value => filters.VerticalLines = value, 1, ProcessImage);
        BindNumber(BorderAdvancedText, 0, 500, 0, value => filters.BorderAdvanced = value, 1, ProcessImage);
        BindNumber(OutlineAdvancedText, 0, 500, 0, value => filters.OutlineAdvanced = value, 1, ProcessImage);
        BindNumber(InlineAdvancedText, 0, 500, 0, value => filters.InlineAdvanced = value, 1, ProcessImage);
        BindNumber(InlineBorderAdvancedText, 0, 500, 0, value => filters.InlineBorderAdvanced = value, 1, ProcessImage);
        BindNumber(ErosionAdvancedText, 0, 500, 0, value => filters.ErosionAdvanced = value, 1, ProcessImage);

        // Config
        RefreshConfigsButton.Click += (_, _) => RefreshConfigList();
        SelectFolderElement.Click += SetConfigFolderViaDialog;
        SaveConfigButton.Click += SaveConfigViaDialog;
        OpenConfigElement.Click += LoadConfigViaDialog;
        LoadSelectButton.Click += LoadSelectedConfig;
        ConfigsListBox.DoubleTapped += LoadSelectedConfig;
        ResetButton.Click += (_, _) => ResetSettings();
        RefreshConfigList();

        LoadLastSettings();
        Loc.Changed += UpdateTexts;
        Closed += (_, _) =>
        {
            Loc.Changed -= UpdateTexts;
            Drawing.Ended -= ShowContinueButton;
            Drawing.Ended -= ShowEstimate;
            Input.taskHook.KeyReleased -= ContinueOnKeyReleased;
        };
        UpdateTexts();
        ShowSize();

        Input.Start();
    }

    // User Configuration Handles

    public static FilePickerFileType ConfigsFileFilter { get; } = new("AutoDraw Config Files")
    {
        Patterns = new[] { "*.drawcfg" }
    };

    public static FilePickerFileType PngFileFilter { get; } = new("Portable Network Graphics")
    {
        Patterns = new[] { "*.png" }
    };

    /// <summary>
    ///     Connects a text box to a number. Only digits are accepted, the value is always within the limits, and an empty
    ///     box gets its default value back when it is left.
    /// </summary>
    /// <param name="step">What one notch of the mouse wheel adds.</param>
    /// <param name="turned">Runs after the number was changed with the wheel.</param>
    private static void BindNumber(TextBox box, int min, int max, int fallback, Action<int> apply, int step = 1, Action? turned = null)
    {
        void Update()
        {
            var digits = new string((box.Text ?? "").Where(char.IsAsciiDigit).ToArray());
            if (digits != box.Text) box.Text = digits;
            apply(Utils.ParseNumber(digits, min, max, fallback));
        }

        box.TextChanging += (_, _) => Update();
        box.LostFocus += (_, _) => box.Text = Utils.ParseNumber(box.Text, min, max, fallback).ToString();
        NumberWheel.Attach(box, min, max, step, fallback, turned);
        Update();
    }

    /// <summary>Shows or hides the settings of a mode, and scrolls to them.</summary>
    private static void Open(Control panel, bool open)
    {
        panel.IsVisible = open;
        if (open) Dispatcher.UIThread.Post(() => panel.BringIntoView(), DispatcherPriority.Background);
    }

    /// <summary>Sets the texts that cannot be bound in XAML, because they contain values.</summary>
    private void UpdateTexts()
    {
        ToolTip.SetTip(RunButton, Loc.Get("Tip_RunButton", Config.KeyName(Config.Keybind_StartDrawing),
            Config.KeyName(Config.Keybind_StopDrawing), Config.KeyName(Config.Keybind_PauseDrawing)));

        ShowContinueButton();
        SelectedConfigLabel.Content = Loc.Get("ConfigSelected") + (_loadedConfigName is null ? "" : $" - {_loadedConfigName}");

        // The closed ComboBox keeps showing the old text until the selection changes.
        var algorithm = AlgorithmSelection.SelectedIndex;
        AlgorithmSelection.SelectedIndex = -1;
        AlgorithmSelection.SelectedIndex = algorithm;

        UpdateActionsContext();
        ShowPalette();
        ShowTool();
    }

    private static void ShowError(string message)
    {
        new MessageBox().ShowMessageBox(Loc.Get("Error"), message, "error");
    }

    // Core Functions

    private void Cleanup()
    {
        SaveLastSettings();
        Drawing.Halt();
        ScreenPicker.Stop();
        _preview?.Close();
        _devwindow?.Close();
        _settings?.Close();
        _aiPrompt?.Close();
        _actionPrompt?.Close();
        _textPrompt?.Close();
        AreaPicker.Finish(null);
        // The input hook is not disposed here: events that are still arriving would crash the app while it closes.
    }

    private ImageProcessing.Filters GetSelectFilters()
    {
        var filters = ImageProcessing._currentFilters;
        filters.MinThreshold = (byte)_minBlackThreshold;
        filters.MaxThreshold = (byte)_maxBlackThreshold;
        filters.AlphaThreshold = (byte)_alphaThresh;
        filters.Invert = InvertFilterCheck.IsChecked ?? false;
        filters.Outline = OutlineFilterCheck.IsChecked ?? false;
        filters.Crosshatch = CrosshatchFilterCheck.IsChecked ?? false;
        filters.DiagCrosshatch = DiagCrossFilterCheck.IsChecked ?? false;
        filters.Dither = DitherFilterCheck.IsChecked ?? false;
        return filters;
    }

    // External Window Opening/Closing Handles

    private void ImageAIGenerationOnClick(object? sender, RoutedEventArgs e)
    {
        OpenAi(false);
    }

    private void OpenSettingsOnClick(object? sender, RoutedEventArgs e)
    {
        if (_settings is null)
        {
            _settings = new Settings();
            _settings.Closed += (_, _) =>
            {
                _settings = null;
                UpdateTexts(); // The shortcut keys may have changed.
            };
            _settings.Show();
        }

        _settings.Activate();
    }

    private void OpenDevWindow()
    {
        if (_devwindow is null)
        {
            _devwindow = new DevTest();
            _devwindow.Closed += (_, _) => _devwindow = null;
            _devwindow.Show();
        }

        _devwindow.Activate();
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) return;
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && e.GetPosition(this).Y <= 20)
            BeginMoveDrag(e);
    }

    // Base UI Handles

    private async void OpenButtonOnClick(object? sender, RoutedEventArgs e)
    {
        var file = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Loc.Get("DialogOpenImage"),
            FileTypeFilter = new[] { FilePickerFileTypes.ImageAll },
            AllowMultiple = false
        });

        if (file.Count == 1) ImportImage(file[0].TryGetLocalPath());
    }

    private void RunButtonOnClick(object? sender, RoutedEventArgs e)
    {
        if (Drawing.IsDrawing || _openingPreview || _preview is not null) return;
        // The preview shows the result, so this step does not have to be pressed separately.
        if (_processedBitmap is null) ProcessButtonOnClick(sender, e);
        else FinishRotation();
        if (_processedBitmap is null || _preFxBitmap is null) return;

        if (!ImageProcessing.HasSomethingToDraw(_processedBitmap, _palette is not null))
        {
            ShowError(Loc.Get("ErrorNothingToDraw"));
            return;
        }

        if (MissingPosition() is { } missing)
        {
            ShowError(missing);
            return;
        }

        // A copy, because the image can be changed or closed here while it is being drawn.
        OpenPreview(_processedBitmap.Copy(), DrawnColor(), options: CreatePlanOptions());
    }

    /// <summary>Shows the stopped drawing where it was, so that it can be lined up before continuing.</summary>
    private void ContinueButtonOnClick(object? sender, RoutedEventArgs e)
    {
        if (Drawing.IsDrawing || _openingPreview || _preview is not null || Drawing.Unfinished is not { } unfinished) return;
        Drawing.LastPos = unfinished.Position;
        OpenPreview(unfinished.Image.Copy(), unfinished.ColorHex, unfinished);
    }

    private void ContinueOnKeyReleased(object? sender, KeyboardHookEventArgs e)
    {
        if (e.Data.KeyCode == Config.Keybind_ContinueDrawing) Dispatcher.UIThread.Post(ContinueNow);
    }

    /// <summary>Continues the stopped drawing in the same place, without showing the preview.</summary>
    private void ContinueNow()
    {
        if (Drawing.IsDrawing)
        {
            Drawing.IsPaused = false;
            return;
        }

        if (_openingPreview || _preview is not null || Drawing.Unfinished is not { } unfinished) return;
        // The key may have been pressed only to choose it as a shortcut or to type.
        if (_settings is { IsActive: true } || _actionPrompt is { IsActive: true }) return;

        // This window must not cover the canvas.
        WindowState = WindowState.Minimized;
        Drawing.Start(unfinished.Image.Copy(), unfinished.Position, _actionStack.ToArray(), unfinished.ColorHex, unfinished);
    }

    /// <summary>Offers to continue a drawing that was stopped before the app was closed, or that a crash ended.</summary>
    private async void ContinueAfterRestart()
    {
        await Drawing.LoadUnfinished();
        ShowContinueButton();
    }

    private void ShowContinueButton()
    {
        ContinueButton.IsVisible = Drawing.Unfinished is not null;
        if (Drawing.Unfinished is { } unfinished)
            ToolTip.SetTip(ContinueButton, Loc.Get("Tip_ContinueButton", unfinished.Percentage,
                Config.KeyName(Config.Keybind_StartDrawing), Config.KeyName(Config.Keybind_ContinueDrawing)));
    }

    private async void OpenPreview(SKBitmap image, string colorHex, UnfinishedDrawing? resume = null, PlanOptions? options = null)
    {
        // The button is still being animated. Avalonia can crash when its window disappears in the middle of that.
        _openingPreview = true;
        await Task.Delay(150);
        _openingPreview = false;
        if (!IsVisible) return;

        // Windows doesn't ask for permissions before mouse movement, Linux (wayland) and macOS require it.
        // We just create an empty Mouse Movement to trigger the popup
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            var hook = new TaskPoolGlobalHook();
            hook.MouseMoved += (_, _) => { }; // Start listening for input
            hook.RunAsync();
        }

        SaveLastSettings();
        _preview = new Preview();
        _preview.Closed += (_, _) => _preview = null;
        _preview.ReadyDraw(image, _actionStack.ToArray(), colorHex, resume, options);
        WindowState = WindowState.Minimized;
    }

    private async void ImageSaveImageOnClick(object? sender, RoutedEventArgs e)
    {
        if (_processedBitmap is null)
        {
            ShowError(Loc.Get(_preFxBitmap is null ? "ErrorNoImage" : "ErrorNotProcessed"));
            return;
        }

        using var encodedData = _processedBitmap.Encode(SKEncodedImageFormat.Png, 100);
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = Loc.Get("DialogSaveImage"),
            FileTypeChoices = new[] { PngFileFilter },
            SuggestedFileName = "autodraw",
            DefaultExtension = "png"
        });
        if (file is null) return;

        await using var stream = await file.OpenWriteAsync();
        encodedData.SaveTo(stream);
    }

    private void ImageClearImageOnClick(object? sender, RoutedEventArgs e)
    {
        ClearImage();
        ShowSize();
    }

    // Size

    /// <summary>The size of the drawing compared to the opened image.</summary>
    public double Percentage =>
        _preFxBitmap is null || _rawBitmap is null ? 100
        : _widthLock > 0 ? 100d * _preFxBitmap.Height / _rawBitmap.Height
        : 100d * _preFxBitmap.Width / _rawBitmap.Width;

    public double MaxPercentage =>
        _rawBitmap is null ? 100 : Math.Max(1, Math.Min(500, 100d * MaxImageSize / Math.Max(_rawBitmap.Width, _rawBitmap.Height)));

    public bool SizeIsLocked => _widthLock > 0 || _heightLock > 0;

    /// <summary>Changes the size while the preview is open. Locked sides stay as they are.</summary>
    /// <returns>What the preview needs to show and draw it. The preview becomes the owner of the bitmap.</returns>
    public (SKBitmap Image, string ColorHex, PlanOptions? Options)? ResizeForPreview(double percentage)
    {
        if (_rawBitmap is null || _processedBitmap is null) return null;
        ResizeImage(_rawBitmap.Width * percentage / 100, _rawBitmap.Height * percentage / 100);
        ShowSize();
        return (_processedBitmap.Copy(), DrawnColor(), CreatePlanOptions());
    }

    private string DrawnColor()
    {
        if (_palette is not null) return _palette.First(color => !color.Skip).Hex;
        var strength = ImageProcessing._currentFilters.HandDrawn;
        if (strength == 0) return ImageProcessing.GetDrawnColorHex(_preFxBitmap!, _processedBitmap!);
        // The colours have to be bent like the lines, otherwise they are read next to them.
        using var bent = HandDrawn.Bend(_preFxBitmap!, strength, true);
        return ImageProcessing.GetDrawnColorHex(bent, _processedBitmap!);
    }

    /// <summary>Updates the slider and the size boxes, except for the one that the user is typing in.</summary>
    private void ShowSize(Control? except = null)
    {
        _inChange = true;
        var percentage = Percentage;

        if (except != WidthInput) WidthInput.Text = _preFxBitmap?.Width.ToString() ?? "";
        if (except != HeightInput) HeightInput.Text = _preFxBitmap?.Height.ToString() ?? "";
        if (except != PercentageNumber) PercentageNumber.Text = $"{Math.Round(percentage)}%";
        if (except != SizeSlider) SizeSlider.Value = percentage;

        var hasImage = _preFxBitmap is not null;
        WidthInput.IsEnabled = hasImage && _widthLock == 0;
        HeightInput.IsEnabled = hasImage && _heightLock == 0;
        PercentageNumber.IsEnabled = SizeSlider.IsEnabled = hasImage && (_widthLock == 0 || _heightLock == 0);
        WidthLock.IsEnabled = HeightLock.IsEnabled = hasImage;
        _inChange = false;
    }

    private void SizeSliderOnValueChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        // Resizing takes time, so wait for a short pause in the movement. The last value is never skipped.
        if (!_inChange && !_sliderTimer.IsEnabled) _sliderTimer.Start();
    }

    private void ApplySlider()
    {
        _sliderTimer.Stop();
        if (_rawBitmap is null) return;
        ResizeImage(_rawBitmap.Width * SizeSlider.Value / 100, _rawBitmap.Height * SizeSlider.Value / 100);
        ShowSize(SizeSlider);
    }

    private void PercentageNumberOnTextChanged(object? sender, TextChangingEventArgs e)
    {
        if (_inChange || _rawBitmap is null) return;
        var percentage = Utils.ParseNumber(PercentageNumber.Text, 1, 500, 0);
        if (percentage == 0) return;
        ResizeImage(_rawBitmap.Width * percentage / 100d, _rawBitmap.Height * percentage / 100d);
        ShowSize(PercentageNumber);
    }

    private void SizeInputOnTextChanged(TextBox box)
    {
        if (_inChange || _rawBitmap is null || _preFxBitmap is null) return;
        var size = Utils.ParseNumber(box.Text, 1, MaxImageSize, 0);
        if (size == 0) return;

        var keepRatio = UnlockAspectRatioCheckBox.IsChecked != true;
        var ratio = (double)_rawBitmap.Width / _rawBitmap.Height;
        if (box == WidthInput) ResizeImage(size, keepRatio ? size / ratio : _preFxBitmap.Height);
        else ResizeImage(keepRatio ? size * ratio : _preFxBitmap.Width, size);
        ShowSize(box);
    }

    private static void ShowLock(Image image, bool locked)
    {
        image.Classes.Clear();
        image.Classes.Add(locked ? "LockedIcon" : "UnlockedIcon");
    }

    private void HeightLockOnClick(object? sender, RoutedEventArgs e)
    {
        _heightLock = _heightLock > 0 ? 0 : _preFxBitmap?.Height ?? 0;
        ShowLock(HeightLockImage, _heightLock > 0);
        ShowSize();
    }

    private void WidthLockOnClick(object? sender, RoutedEventArgs e)
    {
        _widthLock = _widthLock > 0 ? 0 : _preFxBitmap?.Width ?? 0;
        ShowLock(WidthLockImage, _widthLock > 0);
        ShowSize();
    }

    // Toolbar Handles

    public async void PasteControl()
    {
        if (Clipboard is null) return;
        try
        {
            var files = await Clipboard.GetDataAsync(DataFormats.Files) as IEnumerable<IStorageItem>;
            if (files?.FirstOrDefault()?.TryGetLocalPath() is { } path)
                ImportImage(path);
            else if (await Clipboard.GetDataAsync("PNG") is byte[] image)
                ImportImage(null, image);
            else if (Native.ClipboardImage() is { } bitmap)
                ImportImage(null, bitmap);
            else if (await Clipboard.GetTextAsync() is { } text && ImageTools.IsAddress(text))
                await ImportAddress(text);
            else
                ShowError(Loc.Get("ErrorPaste"));
        }
        catch (Exception ex)
        {
            Utils.Log(ex);
            ShowError(Loc.Get("ErrorPaste"));
        }
    }

    // Configs

    private async void SetConfigFolderViaDialog(object? sender, RoutedEventArgs e)
    {
        var folder = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { AllowMultiple = false });
        if (folder.Count != 1 || folder[0].TryGetLocalPath() is not { } path) return;
        Config.SetEntry("ConfigFolder", path);
        RefreshConfigList();
    }

    public void LoadConfig(string path)
    {
        string[] lines;
        SavedSettings? saved = null;
        try
        {
            lines = File.ReadAllLines(path);
            if (lines.Length > 7 && !string.IsNullOrWhiteSpace(lines[7])) saved = SavedSettings.Parse(lines[7]);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            ShowError(Loc.Get("ErrorConfig", ex.Message));
            RefreshConfigList();
            return;
        }

        ApplyConfig(lines, saved, true);
        _loadedConfigName = Path.GetFileNameWithoutExtension(path);
        UpdateTexts();
    }

    /// <param name="everything">False leaves the advanced settings and the automation list as they are.</param>
    private void ApplyConfig(string[] lines, SavedSettings? saved, bool everything)
    {
        // Older files can have fewer lines. Values that are missing stay as they are.
        void Load(int line, TextBox box)
        {
            if (lines.Length > line && lines[line].Any(char.IsAsciiDigit)) box.Text = lines[line].Trim();
        }

        Load(0, DrawIntervalElement);
        Load(1, ClickDelayElement);
        Load(2, maxBlackThresholdElement);
        Load(3, AlphaThresholdElement);
        if (lines.Length > 4 && bool.TryParse(lines[4], out var freeDraw)) FreeDrawCheckbox.IsChecked = freeDraw;
        // Line 5 is not used anymore.
        Load(6, minBlackThresholdElement);
        if (saved is not null) ApplySavedSettings(saved, everything);
    }

    private async void SaveConfigViaDialog(object? sender, RoutedEventArgs e)
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = Loc.Get("DialogSaveConfig"),
            FileTypeChoices = new[] { ConfigsFileFilter },
            SuggestedFileName = _loadedConfigName ?? "autodraw",
            SuggestedStartLocation = await ConfigFolder(),
            DefaultExtension = "drawcfg"
        });
        if (file is null) return;

        await using (var stream = await file.OpenWriteAsync())
        await using (var writer = new StreamWriter(stream))
        {
            await writer.WriteAsync(SerializeConfig());
        }

        // Without a chosen folder the list would stay empty.
        if (!Directory.Exists(Config.GetEntry("ConfigFolder")) && Path.GetDirectoryName(file.TryGetLocalPath()) is { } folder)
            Config.SetEntry("ConfigFolder", folder);
        RefreshConfigList();
    }

    private async Task<IStorageFolder?> ConfigFolder()
    {
        return Config.GetEntry("ConfigFolder") is { } folder && Directory.Exists(folder)
            ? await StorageProvider.TryGetFolderFromPathAsync(folder)
            : null;
    }

    private static string LastSettingsPath => Path.Combine(Config.FolderPath, "last.drawcfg");

    /// <summary>Keeps the settings for the next start.</summary>
    private void SaveLastSettings()
    {
        try
        {
            File.WriteAllText(LastSettingsPath, SerializeConfig());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Utils.Log(ex);
        }
    }

    /// <summary>Loads the settings of the last start. The automation list stays empty, so that nothing is clicked by surprise.</summary>
    private void LoadLastSettings()
    {
        try
        {
            if (!File.Exists(LastSettingsPath)) return;
            var lines = File.ReadAllLines(LastSettingsPath);
            var saved = lines.Length > 7 ? SavedSettings.Parse(lines[7]) : null;
            ApplyConfig(lines, saved, false);
            // 127 was the default of older versions, so it is only a choice of the user in newer files.
            if (saved?.KoleativeMode is null && _maxBlackThreshold == 127) maxBlackThresholdElement.Text = DefaultMaximum.ToString();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            Utils.Log(ex); // The defaults are used.
        }
    }

    /// <summary>Puts the General and Filters tabs back to how they are after the installation.</summary>
    private void ResetSettings()
    {
        ApplyConfig(new[] { "7500", "600", DefaultMaximum.ToString(), "127", "False", "", "0" }, new SavedSettings(), false);
        _loadedConfigName = null;
        UpdateTexts();
        if (_processedBitmap is not null) ProcessImage();
    }

    public string SerializeConfig()
    {
        var filters = GetSelectFilters();
        var saved = new SavedSettings
        {
            Algorithm = Math.Max(0, AlgorithmSelection.SelectedIndex),
            Invert = filters.Invert,
            Outline = filters.Outline,
            Crosshatch = filters.Crosshatch,
            DiagCrosshatch = filters.DiagCrosshatch,
            HorizontalLines = filters.HorizontalLines,
            VerticalLines = filters.VerticalLines,
            Border = filters.BorderAdvanced,
            OutlineAdvanced = filters.OutlineAdvanced,
            InlineAdvanced = filters.InlineAdvanced,
            InlineBorder = filters.InlineBorderAdvanced,
            Erosion = filters.ErosionAdvanced,
            LineArt = filters.LineArt,
            Dither = filters.Dither,
            HandDrawn = filters.HandDrawn,
            Koleative = Drawing.Koleative,
            HumanLevel = HumanMouse.Level,
            FreeDrawMode = Drawing.FreeDrawMode,
            KoleativeMode = Drawing.KoleativeMode,
            Actions = _actionStack.Select(SavedAction.From).ToList(),
            Advanced = _advanced
        };

        return string.Join("\r\n", Drawing.Interval, Drawing.ClickDelay, _maxBlackThreshold, _alphaThresh,
            Drawing.FreeDraw2, "", _minBlackThreshold, saved.Serialize());
    }

    private void ApplySavedSettings(SavedSettings saved, bool everything)
    {
        AlgorithmSelection.SelectedIndex = Math.Clamp(saved.Algorithm, 0, AlgorithmSelection.ItemCount - 1);

        InvertFilterCheck.IsChecked = saved.Invert;
        OutlineFilterCheck.IsChecked = saved.Outline;
        CrosshatchFilterCheck.IsChecked = saved.Crosshatch;
        DiagCrossFilterCheck.IsChecked = saved.DiagCrosshatch;
        // The boxes check the limits themselves.
        HorizontalFilterText.Text = saved.HorizontalLines.ToString();
        VerticalFilterText.Text = saved.VerticalLines.ToString();
        BorderAdvancedText.Text = saved.Border.ToString();
        OutlineAdvancedText.Text = saved.OutlineAdvanced.ToString();
        InlineAdvancedText.Text = saved.InlineAdvanced.ToString();
        InlineBorderAdvancedText.Text = saved.InlineBorder.ToString();
        ErosionAdvancedText.Text = saved.Erosion.ToString();
        LineArtText.Text = saved.LineArt.ToString();
        DitherFilterCheck.IsChecked = saved.Dither;
        HandDrawnText.Text = saved.HandDrawn.ToString();
        KoleativeCheckbox.IsChecked = saved.Koleative;
        // Older files do not have them.
        FreeDrawSplit.Text = (saved.FreeDrawMode?.SplitEvery ?? 10_000).ToString();
        FreeDrawTime.Text = (saved.FreeDrawMode?.ShortestLine ?? 1000).ToString();
        KoleativeSplit.Text = (saved.KoleativeMode?.SplitEvery ?? 5000).ToString();
        KoleativeTime.Text = (saved.KoleativeMode?.ShortestLine ?? 100).ToString();
        KoleativeSpacing.Text = (saved.KoleativeMode?.Spacing ?? 4).ToString();
        HumanLevelText.Text = saved.HumanLevel.ToString();

        if (!everything) return;
        // Loading a config never switches the advanced settings on, that is always up to the user.
        if (saved.Advanced is not null) LoadAdvanced(saved.Advanced.Checked());

        // An action window that is still open belongs to the old list.
        _actionPrompt?.Close();
        _actionStack.Clear();
        _actionStack.AddRange(saved.Actions.Select(action => action.ToAction()));
        UpdateActionsContext();
    }

    private async void LoadConfigViaDialog(object? sender, RoutedEventArgs e)
    {
        var file = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Loc.Get("DialogOpenConfig"),
            FileTypeFilter = new[] { ConfigsFileFilter },
            SuggestedStartLocation = await ConfigFolder(),
            AllowMultiple = false
        });

        if (file.Count == 1 && file[0].TryGetLocalPath() is { } path) LoadConfig(path);
    }

    private void RefreshConfigList()
    {
        var configFolder = Config.GetEntry("ConfigFolder");
        ConfigsListBox.ItemsSource = Directory.Exists(configFolder)
            ? Directory.GetFiles(configFolder, "*.drawcfg").Select(Path.GetFileNameWithoutExtension).ToArray()
            : Array.Empty<string>();
    }

    private void LoadSelectedConfig(object? sender, RoutedEventArgs e)
    {
        if (ConfigsListBox.SelectedItem is not string name || Config.GetEntry("ConfigFolder") is not { } folder) return;
        LoadConfig(Path.Combine(folder, name + ".drawcfg"));
    }

    // Actions

    public void ClickActionObject(InputAction action)
    {
        OpenActionPrompt(action);
    }

    public void AddAction()
    {
        OpenActionPrompt(null);
    }

    private void OpenActionPrompt(InputAction? existing)
    {
        if (_actionPrompt is not null)
        {
            _actionPrompt.Activate();
            return;
        }

        var prompt = _actionPrompt = new ActionPrompt(existing);
        prompt.Closed += (_, _) =>
        {
            _actionPrompt = null;
            var index = existing is null ? -1 : _actionStack.IndexOf(existing);
            if (prompt.Deleted && index >= 0) _actionStack.RemoveAt(index);
            else if (prompt.Result is not null && index >= 0) _actionStack[index] = prompt.Result;
            else if (prompt.Result is not null) _actionStack.Add(prompt.Result);
            UpdateActionsContext();
        };
        prompt.Show();
    }

    private void UpdateActionsContext()
    {
        ActionsContext.Clear();
        foreach (var action in _actionStack)
        {
            var detail = action.Position is { } position ? $"X: {position.X}, Y: {position.Y}"
                : action.Action == InputAction.ActionType.WriteString ? action.Data
                : Config.KeyName(action.Data ?? "");
            ActionsContext.Add(new ActionDisp { Text = $"{Loc.Get("Action" + action.Action)}  -  {detail}", BoundAction = action });
        }

        ShowEstimate();
    }
}
