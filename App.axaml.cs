using System;
using System.IO;
using System.Threading.Tasks;
using AsyncImageLoader;
using AsyncImageLoader.Loaders;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;

namespace Autodraw;

public class App : Application
{
    public const string DefaultTheme = "avares://Autodraw/Styles/dark.axaml";
    public static string CurrentTheme = Config.GetEntry("theme") ?? DefaultTheme;

    public static bool SavedIsDark = Config.GetBool("isDarkTheme", true);

    private static int themeIndex = 5;

    /// <summary>Loads a theme from text. Returns a report for the theme editor.</summary>
    public static string LoadThemeFromString(string themeText, bool isDark = true, string themeUri = "")
    {
        try
        {
            var report = ApplyThemeText(themeText, isDark, themeUri);
            return report + "# Theme loaded successfully!\n";
        }
        catch (Exception ex)
        {
            // The styles are only replaced after the new theme was parsed, so the current theme is still active.
            Utils.Log(ex);
            return $"# Theme has failed to load successfully due to an error.\n{ex.Message}\n Full message:\n{ex}";
        }
    }

    private static string ApplyThemeText(string text, bool isDark, string themeUri)
    {
        var report = "";
        text = text.Replace("file:./", AppDomain.CurrentDomain.BaseDirectory);
        if (themeUri != "")
            text = text.Replace("style:./", Path.GetDirectoryName(themeUri) + Path.DirectorySeparatorChar);
        else
            report += "- You have not saved this theme, so it won't parse style:./.\n\n";

        var markedDark = text.Contains("<!--#DarkTheme-->");
        var markedLight = text.Contains("<!--#LightTheme-->");
        if (markedDark && markedLight) throw new FormatException("A theme cannot be both #DarkTheme and #LightTheme.");
        if (markedDark) isDark = true;
        if (markedLight) isDark = false;

        // This is a bugfix, no joke. Somehow fixes any sort of avalonia parsing errors.
        // Please push to github.com/Avalonia, its revolutionary.
        Console.WriteLine(typeof(Binding));

        SetTheme(AvaloniaRuntimeXamlLoader.Parse<Styles>(text), isDark);
        if (themeUri != "") RememberTheme(themeUri, isDark);
        return report;
    }

    private static void SetTheme(IStyle theme, bool isDark)
    {
        Current!.RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
        if (Current.Styles.Count > themeIndex) Current.Styles.RemoveAt(themeIndex);
        Current.Styles.Add(theme);
    }

    private static void RememberTheme(string themeUri, bool isDark)
    {
        CurrentTheme = themeUri;
        SavedIsDark = isDark;
        Config.SetEntry("theme", themeUri);
        Config.SetEntry("isDarkTheme", isDark.ToString());
    }

    /// <summary>Loads a built-in theme (avares://) or a theme file. Returns null, or the error message.</summary>
    public static string? LoadTheme(string themeUri, bool isDark = true)
    {
        try
        {
            if (themeUri.StartsWith("avares://"))
            {
                SetTheme((IStyle)AvaloniaXamlLoader.Load(new Uri(themeUri)), isDark);
                RememberTheme(themeUri, isDark);
            }
            else
            {
                ApplyThemeText(File.ReadAllText(themeUri), isDark, themeUri);
            }

            return null;
        }
        catch (Exception ex)
        {
            Utils.Log(ex);
            return ex.Message;
        }
    }

    public override void Initialize()
    {
        Config.init();
        AvaloniaXamlLoader.Load(this);
        ImageLoader.AsyncImageLoader = new DiskCachedWebImageLoader(Config.CachePath);

        // The saved theme can be deleted or broken. Start with the default one instead.
        if (LoadTheme(CurrentTheme, SavedIsDark) is not null) LoadTheme(DefaultTheme);

        RegisterGlobalExceptionHandlers();
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Other open windows must not keep the app alive after the main window is closed.
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
            var window = new MainWindow();
            window.SetUpUpdates(Updater.Start());
            desktop.MainWindow = window;
        }

        base.OnFrameworkInitializationCompleted();
    }
    
    private void RegisterGlobalExceptionHandlers()
    {
        // Handle UI thread exceptions
        Dispatcher.UIThread.UnhandledException += (_, e) =>
        {
            e.Handled = true;
            ReportError(e.Exception);
        };

        // The process is about to end here, so all that is left to do is to write it down.
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Utils.Log(e.ExceptionObject);

        // Handle unobserved task exceptions
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            e.SetObserved();
            Utils.Log(e.Exception);
        };
    }

    private static bool _showingError;

    /// <summary>Logs the error and shows it to the user. Can be called from any thread.</summary>
    public static void ReportError(Exception exception)
    {
        Utils.Log(exception);
        Dispatcher.UIThread.Post(() =>
        {
            // An error that keeps repeating must not fill the screen with windows.
            if (_showingError) return;
            _showingError = true;
            var box = new MessageBox();
            box.Closed += (_, _) => _showingError = false;
            box.ShowMessageBox(Loc.Get("ErrorUnexpected"), exception.Message, "error");
        });
    }
}
