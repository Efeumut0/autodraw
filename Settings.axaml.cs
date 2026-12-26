using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.TextMate;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SharpHook;
using SharpHook.Native;
using TextMateSharp.Grammars;

namespace Autodraw;

public partial class Settings : Window
{
    private static readonly string[] ThemeExtensions = { ".axaml", ".laxaml", ".daxaml" };

    private readonly FilePickerFileType[] filetype =
    {
        new("All Theme Types") { Patterns = new[] { "*.axaml", "*.daxaml", "*.laxaml" }, MimeTypes = new[] { "*/*" } },
        new("Default Theme") { Patterns = new[] { "*.axaml" }, MimeTypes = new[] { "*/*" } },
        FilePickerFileTypes.All
    };

    private Grid? _currentTab;
    private readonly List<(Button Button, string Entry, Func<KeyCode> Get, Action<KeyCode> Set)> _keys = new();
    private Button? _keybindButton;
    private EventHandler<KeyboardHookEventArgs>? _keybindHandler;
    private bool _loadingOnlineThemes;
    private string _savedLocation = "";
    private bool _textmateLoaded;

    public Settings()
    {
        InitializeComponent();

        // Main Handle
        CloseAppButton.Click += (_, _) => Close();

        // General
        ShowPopup.IsChecked = Drawing.ShowPopup;
        NoRescan.IsChecked = Drawing.NoRescan;
        PauseOnMouseMove.IsChecked = Drawing.PauseOnMouseMove;
        PauseOnWindowChange.IsChecked = Drawing.PauseOnWindowChange;
        AltMouseControl.IsChecked = Input.forceUio;
        LogFile.IsChecked = Utils.LoggingEnabled;

        BindCheckBox(ShowPopup, "showPopup", value => Drawing.ShowPopup = value);
        BindCheckBox(NoRescan, "noRescan", value => Drawing.NoRescan = value);
        BindCheckBox(PauseOnMouseMove, "pauseOnMouseMove", value => Drawing.PauseOnMouseMove = value);
        BindCheckBox(PauseOnWindowChange, "pauseOnWindowChange", value => Drawing.PauseOnWindowChange = value);
        BindCheckBox(AltMouseControl, "forceAlternativeMouse", value => Input.forceUio = value);
        BindCheckBox(LogFile, "logsEnabled", value => Utils.LoggingEnabled = value);

        // Updates
        AutoUpdate.IsChecked = Updater.Enabled;
        AutoUpdate.IsCheckedChanged += (_, _) => Updater.Enabled = AutoUpdate.IsChecked == true;
        CheckUpdate.Click += (_, _) => _ = Updater.Check(true);
        Updater.Changed += ShowUpdate;

        //  Keybinds
        BindKey(ChangeKeybind_StartDrawing, "Keybind_StartDrawing", () => Config.Keybind_StartDrawing, key => Config.Keybind_StartDrawing = key);
        BindKey(ChangeKeybind_StopDrawing, "Keybind_StopDrawing", () => Config.Keybind_StopDrawing, key => Config.Keybind_StopDrawing = key);
        BindKey(ChangeKeybind_LockPreview, "Keybind_LockPreview", () => Config.Keybind_LockPreview, key => Config.Keybind_LockPreview = key);
        BindKey(ChangeKeybind_PauseDrawing, "Keybind_PauseDrawing", () => Config.Keybind_PauseDrawing, key => Config.Keybind_PauseDrawing = key);
        BindKey(ChangeKeybind_ContinueDrawing, "Keybind_ContinueDrawing", () => Config.Keybind_ContinueDrawing, key => Config.Keybind_ContinueDrawing = key);
        BindKey(ChangeKeybind_SkipBacktrace, "Keybind_SkipRescan", () => Config.Keybind_SkipRescan, key => Config.Keybind_SkipRescan = key);

        // OpenAI key
        OpenAiKey.Text = Config.GetEntry("OpenAIKey");
        SaveOpenAiKey.Click += (_, _) =>
        {
            var key = OpenAiKey.Text?.Trim();
            Config.SetEntry("OpenAIKey", string.IsNullOrEmpty(key) ? null : key);
            KeySavedLabel.IsVisible = true;
        };
        OpenAiKey.TextChanged += (_, _) => KeySavedLabel.IsVisible = false;
        RevealAiKey.Click += (_, _) => OpenAiKey.RevealPassword = !OpenAiKey.RevealPassword;

        //  Theme editor
        DarkLightThemeToggle.Click += ToggleTheme_Click;
        NewTheme.Click += NewTheme_Click;
        SaveTheme.Click += SaveTheme_Click;
        OpenTheme.Click += OpenTheme_Click;
        LoadTheme.Click += (_, _) => ThemeOutput.Text = App.LoadThemeFromString(ThemeInput.Text ?? "", true, _savedLocation);

        //  Folders
        ThemesLocationTextBox.Text = Config.ThemesPath;
        ThemesLocationFolderButton.Click += (_, _) => PickFolder(ThemesLocationTextBox);
        ThemesLocationSaveButton.Click += ThemesLocationSaveButtonOnClick;

        ImageCacheLocationTextBox.Text = Config.CachePath;
        ImageCacheLocationFolderButton.Click += (_, _) => PickFolder(ImageCacheLocationTextBox);
        ImageCacheLocationSaveButton.Click += ImageCacheLocationSaveButtonOnClick;
        ImageCacheLocationClearButton.Click += ImageCacheLocationClearButtonOnClick;

        // Tabs
        SettingsTabs.SelectionChanged += (_, _) => ShowSelectedTab();
        MarketplaceTabs.SelectionChanged += (_, e) =>
        {
            // The theme lists are inside this control, and their selection events also arrive here.
            if (e.Source == MarketplaceTabs) LoadThemeList();
        };
        SettingsTabs.SelectedItem = DrawingSelector;

        Loc.Changed += UpdateTexts;
        UpdateTexts();
        Closed += (_, _) =>
        {
            Loc.Changed -= UpdateTexts;
            Updater.Changed -= ShowUpdate;
            StopWaitingForKey();
        };
    }

    /// <summary>Sets the texts that cannot be bound in XAML.</summary>
    private void UpdateTexts()
    {
        var suffix = Loc.Language == "tr" ? ".tr.md" : ".md";
        AIGenerationText.Source = new Uri("avares://Autodraw/Assets/AIGenerationTab" + suffix);
        AboutText.Source = new Uri("avares://Autodraw/Assets/autodraw" + suffix);
        ShowUpdate();
        InfoVersion.Content = Loc.Get("InfoVersion", Utils.Version);
        InfoRuntime.Content = Loc.Get("InfoRuntime", RuntimeInformation.FrameworkDescription);
        ToolTip.SetTip(LogFile, Loc.Get("Tip_LogFile", Utils.LogFolder));
    }

    private void ShowUpdate()
    {
        CheckUpdate.IsEnabled = Updater.State is not (UpdateState.Checking or UpdateState.Downloading or UpdateState.Ready);
        UpdateStatus.Text = Updater.State switch
        {
            UpdateState.Checking => Loc.Get("UpdateChecking"),
            UpdateState.UpToDate => Loc.Get("UpdateNone", Utils.Version),
            UpdateState.Downloading => Loc.Get("UpdateDownloading", Updater.NewVersion, Updater.Percent),
            UpdateState.Ready => Loc.Get("UpdateWaiting", Updater.NewVersion),
            UpdateState.Failed => Updater.Error,
            _ => Loc.Get("InfoVersion", Utils.Version)
        };
    }

    private static void ShowError(string message)
    {
        new MessageBox().ShowMessageBox(Loc.Get("Error"), message, "error");
    }

    private void ShowSelectedTab()
    {
        if (SettingsTabs.SelectedItem is not TreeViewItem { Name: { } name }) return;
        var tab = this.FindControl<Grid>(Regex.Replace(name, "Selector$", "") + "Tab");
        if (tab is null) return;

        if (_currentTab is not null)
        {
            _currentTab.Opacity = 0;
            _currentTab.IsHitTestVisible = false;
        }

        tab.Opacity = 1;
        tab.IsHitTestVisible = true;
        _currentTab = tab;

        if (tab == MarketplaceTab) LoadThemeList();
        if (tab == ThemeEditorTab && !_textmateLoaded)
        {
            // Loaded only when needed, because this is slow.
            _textmateLoaded = true;
            InstallGrammar(ThemeInput, ".xml");
            InstallGrammar(ThemeOutput, ".md");
        }
    }

    private static void InstallGrammar(TextEditor editor, string extension)
    {
        var options = new RegistryOptions(ThemeName.DarkPlus);
        editor.InstallTextMate(options)
            .SetGrammar(options.GetScopeByLanguageId(options.GetLanguageByExtension(extension).Id));
    }

    private static void BindCheckBox(CheckBox box, string entry, Action<bool> apply)
    {
        box.IsCheckedChanged += (_, _) =>
        {
            var value = box.IsChecked == true;
            apply(value);
            Config.SetEntry(entry, value.ToString());
        };
    }

    // Keybinds

    private void BindKey(Button button, string entry, Func<KeyCode> get, Action<KeyCode> set)
    {
        _keys.Add((button, entry, get, set));
        button.Content = Config.KeyName(get());
        button.Click += (_, _) =>
        {
            if (_keybindButton is not null) return;
            _keybindButton = button;
            button.Content = Loc.Get("KeyWaiting");

            // Runs on the thread of the global hook.
            _keybindHandler = (_, e) => Dispatcher.UIThread.Post(() =>
            {
                if (_keybindButton != button) return;
                StopWaitingForKey();
                ChangeKey(entry, e.Data.KeyCode);
            });
            Input.taskHook.KeyPressed += _keybindHandler;
        };
    }

    /// <summary>Sets a key. If something else used it, that gets the old key, because one key cannot do two things.</summary>
    private void ChangeKey(string entry, KeyCode key)
    {
        var changed = _keys.First(item => item.Entry == entry);
        var old = changed.Get();
        foreach (var other in _keys.Where(item => item.Entry != entry && item.Get() == key)) Apply(other, old);
        Apply(changed, key);

        static void Apply((Button Button, string Entry, Func<KeyCode> Get, Action<KeyCode> Set) item, KeyCode value)
        {
            item.Set(value);
            Config.SetEntry(item.Entry, value.ToString());
            item.Button.Content = Config.KeyName(value);
        }
    }

    private void StopWaitingForKey()
    {
        if (_keybindHandler is not null) Input.taskHook.KeyPressed -= _keybindHandler;
        _keybindHandler = null;
        _keybindButton = null;
    }

    // Folders

    private async void PickFolder(TextBox target)
    {
        var folder = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { AllowMultiple = false });
        if (folder.Count == 1) target.Text = folder[0].TryGetLocalPath();
    }

    private void ImageCacheLocationClearButtonOnClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (!Directory.Exists(Config.CachePath)) return;
            // Downloaded pictures are named after a hash. Nothing else in the folder may be deleted.
            foreach (var file in Directory.GetFiles(Config.CachePath))
                if (Regex.IsMatch(Path.GetFileName(file), "^[0-9A-Fa-f]{32}$"))
                    File.Delete(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Utils.Log(ex);
            ShowError(Loc.Get("ErrorCacheProtected"));
        }
    }

    private void ImageCacheLocationSaveButtonOnClick(object? sender, RoutedEventArgs e)
    {
        var path = ImageCacheLocationTextBox.Text;
        if (path == Config.CachePath) return;
        if (!Directory.Exists(path))
        {
            ShowError(Loc.Get("ErrorFolder"));
            return;
        }

        // Already KNOW someone's going to put the Cache location in somewhere unsafe like C:/ or System32.
        if (Directory.EnumerateFileSystemEntries(path).Any())
        {
            ShowError(Loc.Get("ErrorFolderNotEmpty"));
            return;
        }

        Config.CachePath = Path.GetFullPath(path);
        Config.SetEntry("SavedCachePath", Config.CachePath);
        ImageCacheLocationTextBox.Text = Config.CachePath;
    }

    private void ThemesLocationSaveButtonOnClick(object? sender, RoutedEventArgs e)
    {
        if (!Directory.Exists(ThemesLocationTextBox.Text))
        {
            ShowError(Loc.Get("ErrorFolder"));
            return;
        }

        Config.ThemesPath = Path.GetFullPath(ThemesLocationTextBox.Text);
        Config.SetEntry("SavedThemesPath", Config.ThemesPath);
        ThemesLocationTextBox.Text = Config.ThemesPath;
    }

    // Marketplace

    public class listedTheme
    {
        public required string Title { get; init; }
        public required string Author { get; init; }
        public required string Description { get; init; }
        public required string Image { get; init; }
        public required string ButtonParameter { get; init; }
    }

    private void LoadThemeList()
    {
        if (MarketplaceTabs.SelectedIndex == 1) LoadOnlineThemeItems();
        else LoadLocalThemeItems();
    }

    public async void LoadOnlineTheme(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { CommandParameter: string json } button) return;
        button.IsEnabled = false;
        try
        {
            var data = JObject.Parse(json);
            var path = await Marketplace.Download((int)data["id"]!);
            await File.WriteAllTextAsync(DataFile(path, "-Data.json"), json);
            new MessageBox().ShowMessageBox(Loc.Get("ThemeInstalledTitle"), Loc.Get("ThemeInstalled", (string?)data["title"] ?? ""));
        }
        catch (Exception ex)
        {
            Utils.Log(ex);
            ShowError(Loc.Get("ErrorTheme", ex.Message));
        }
        finally
        {
            button.IsEnabled = true;
        }
    }

    private async void LoadOnlineThemeItems()
    {
        if (_loadingOnlineThemes) return;
        _loadingOnlineThemes = true;
        MarketplacePleaseWait.Content = Loc.Get("PleaseWait");
        MarketplacePleaseWait.IsVisible = true;
        OnlineThemes.Items.Clear();
        try
        {
            foreach (var theme in (await Marketplace.List("theme")).OfType<JObject>())
            {
                var title = (string?)theme["name"] ?? "";
                var description = (string?)theme["description"] ?? "";
                var author = (string?)theme["username"] ?? "?";
                var id = (string?)theme["id"] ?? "";
                var image = $"https://auto-draw.com/ugc/{theme["author"]}/{id}.png";

                OnlineThemes.Items.Add(new listedTheme
                {
                    Title = title,
                    Description = description,
                    Image = image,
                    Author = Loc.Get("ThemeBy", author),
                    // Saved next to the theme file, so that the installed theme can be listed with the same details.
                    ButtonParameter = JsonConvert.SerializeObject(new Dictionary<string, string>
                    {
                        { "title", title }, { "desc", description }, { "image", image }, { "author", author }, { "id", id }
                    })
                });
            }

            MarketplacePleaseWait.IsVisible = false;
        }
        catch (Exception ex)
        {
            Utils.Log(ex);
            MarketplacePleaseWait.Content = Loc.Get("MarketplaceFailed");
        }
        finally
        {
            _loadingOnlineThemes = false;
        }
    }

    public void LoadLocalTheme(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { CommandParameter: string path }) return;
        // Files can say for themselves whether they are dark. Otherwise the extension tells it.
        var isDark = !path.EndsWith(".laxaml", StringComparison.OrdinalIgnoreCase);
        if (App.LoadTheme(path, isDark) is { } error) ShowError(Loc.Get("ErrorTheme", error));
    }

    private static string DataFile(string theme, string suffix)
    {
        return Path.Combine(Path.GetDirectoryName(theme) ?? "", Path.GetFileNameWithoutExtension(theme) + suffix);
    }

    private void LoadLocalThemeItems()
    {
        MarketplacePleaseWait.IsVisible = false;
        InstalledThemes.Items.Clear();
        if (!Directory.Exists(Config.ThemesPath)) return;

        var themes = Directory.GetFiles(Config.ThemesPath, "*", SearchOption.AllDirectories).Where(file =>
            ThemeExtensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase));
        foreach (var theme in themes)
        {
            JObject? data = null;
            var dataFile = DataFile(theme, "-Data.json");
            try
            {
                if (File.Exists(dataFile)) data = JObject.Parse(File.ReadAllText(dataFile));
            }
            catch (Exception ex) when (ex is JsonException or IOException)
            {
                Utils.Log(ex); // The theme itself can still be used.
            }

            var author = (string?)data?["author"];
            var localImage = DataFile(theme, "-Image.jpeg");
            InstalledThemes.Items.Add(new listedTheme
            {
                Title = (string?)data?["title"] ?? Path.GetFileName(theme),
                Description = (string?)data?["desc"] ?? "",
                Image = (string?)data?["image"] ?? (File.Exists(localImage) ? localImage : ""),
                Author = author is null ? Loc.Get("ThemeLocal") : Loc.Get("ThemeBy", author),
                ButtonParameter = Path.GetFullPath(theme)
            });
        }
    }

    // Theme editor

    private async void OpenTheme_Click(object? sender, RoutedEventArgs e)
    {
        var file = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Loc.Get("DialogOpenTheme"),
            FileTypeFilter = filetype,
            AllowMultiple = false,
            SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(Config.ThemesPath)
        });
        if (file.Count != 1) return;

        using var reader = new StreamReader(await file[0].OpenReadAsync());
        ThemeInput.Text = await reader.ReadToEndAsync();
        _savedLocation = file[0].TryGetLocalPath() ?? "";
    }

    private async void SaveTheme_Click(object? sender, RoutedEventArgs e)
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = Loc.Get("DialogSaveTheme"),
            FileTypeChoices = filetype,
            DefaultExtension = "axaml",
            SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(Config.ThemesPath)
        });
        if (file is null) return;

        await using var writer = new StreamWriter(await file.OpenWriteAsync());
        await writer.WriteAsync(ThemeInput.Text);
        _savedLocation = file.TryGetLocalPath() ?? "";
    }

    private async void NewTheme_Click(object? sender, RoutedEventArgs e)
    {
        using var reader = new StreamReader(AssetLoader.Open(new Uri("avares://Autodraw/Styles/DefaultTheme.txt")));
        ThemeInput.Text = await reader.ReadToEndAsync();
        _savedLocation = "";
    }

    private void ToggleTheme_Click(object? sender, RoutedEventArgs e)
    {
        if (App.CurrentTheme == App.DefaultTheme) App.LoadTheme("avares://Autodraw/Styles/light.axaml", false);
        else App.LoadTheme(App.DefaultTheme);
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) return;
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && e.GetPosition(this).Y <= 20)
            BeginMoveDrag(e);
    }
}
