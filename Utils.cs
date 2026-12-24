using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Numerics;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SharpHook.Native;
using SkiaSharp;
using Vector = Avalonia.Vector;

namespace Autodraw;

public static class ImageExtensions
{
    public static Bitmap ConvertToAvaloniaBitmap(this SKBitmap bitmap)
    {
        using var encodedStream = new MemoryStream();
        bitmap.Encode(encodedStream, SKEncodedImageFormat.Png, 100);
        encodedStream.Seek(0, SeekOrigin.Begin);
        return new Bitmap(encodedStream);
    }
}

public class Config
{
    public static string FolderPath =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AutoDraw");

    public static KeyCode Keybind_StartDrawing = KeyCode.VcLeftShift;
    public static KeyCode Keybind_StopDrawing = KeyCode.VcLeftAlt;
    public static KeyCode Keybind_PauseDrawing = KeyCode.VcF7;
    public static KeyCode Keybind_SkipRescan = KeyCode.VcBackspace;
    public static KeyCode Keybind_LockPreview = KeyCode.VcLeftControl;
    public static KeyCode Keybind_ContinueDrawing = KeyCode.VcF8;
    
    public static Vector2 Preview_LastLockPos = new(0,0);

    public static string ConfigPath = Path.Combine(FolderPath, "config.json");
    public static string ThemesPath = Path.Combine(FolderPath, "Themes");
    public static string CachePath = Path.Combine(FolderPath, "Cache");

    private static readonly object FileLock = new();

    public static void init()
    {
        Directory.CreateDirectory(FolderPath);
        if (!File.Exists(ConfigPath))
        {
            JObject obj = new();
            // Migrates old directory list path (from AutoDraw v1) to the new config file
            var OldPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "AutoDraw");
            if (File.Exists(Path.Combine(OldPath, "dir.txt")) &&
                File.ReadAllText(Path.Combine(OldPath, "dir.txt")).Length != 0)
                obj.Add("ConfigFolder", File.ReadAllText(Path.Combine(OldPath, "dir.txt")));
            File.WriteAllText(ConfigPath, JsonConvert.SerializeObject(obj));
        }

        var bundledStyles = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Styles");
        if (Directory.Exists(bundledStyles)) Utils.Copy(bundledStyles, ThemesPath);

        ThemesPath = LoadFolder("SavedThemesPath", ThemesPath);
        CachePath = LoadFolder("SavedCachePath", CachePath);

        // Get Keybinds
        Keybind_StartDrawing = GetKeybind("Keybind_StartDrawing", Keybind_StartDrawing);
        Keybind_StopDrawing = GetKeybind("Keybind_StopDrawing", Keybind_StopDrawing);
        Keybind_PauseDrawing = GetKeybind("Keybind_PauseDrawing", Keybind_PauseDrawing);
        Keybind_SkipRescan = GetKeybind("Keybind_SkipRescan", Keybind_SkipRescan);
        Keybind_LockPreview = GetKeybind("Keybind_LockPreview", Keybind_LockPreview);
        Keybind_ContinueDrawing = GetKeybind("Keybind_ContinueDrawing", Keybind_ContinueDrawing);

        if (int.TryParse(GetEntry("Preview_LastLockedX"), out var x) &&
            int.TryParse(GetEntry("Preview_LastLockedY"), out var y))
            Preview_LastLockPos = new Vector2(x, y);
    }

    /// <summary>Returns the saved folder, or creates and saves the default one if it is missing.</summary>
    private static string LoadFolder(string entry, string defaultPath)
    {
        var saved = GetEntry(entry);
        if (saved is not null && Directory.Exists(saved)) return saved;
        Directory.CreateDirectory(defaultPath);
        SetEntry(entry, defaultPath);
        return defaultPath;
    }

    private static KeyCode GetKeybind(string entry, KeyCode fallback)
    {
        return Enum.TryParse(GetEntry(entry), out KeyCode key) ? key : fallback;
    }

    /// <summary>Readable name of a key, for example "LeftShift" instead of "VcLeftShift".</summary>
    public static string KeyName(object key)
    {
        var name = key.ToString() ?? "";
        return name.StartsWith("Vc", StringComparison.Ordinal) ? name[2..] : name;
    }

    public static bool GetBool(string entry, bool fallback)
    {
        return bool.TryParse(GetEntry(entry), out var value) ? value : fallback;
    }

    private static JObject ReadConfig()
    {
        try
        {
            return JObject.Parse(File.ReadAllText(ConfigPath));
        }
        catch (JsonException)
        {
            // A damaged file must not stop the app from starting. Keep it, but start over with defaults.
            File.Copy(ConfigPath, ConfigPath + ".broken", true);
            File.WriteAllText(ConfigPath, "{}");
            return new JObject();
        }
    }

    public static string? GetEntry(string entry)
    {
        lock (FileLock)
        {
            return File.Exists(ConfigPath) ? (string?)ReadConfig()[entry] : null;
        }
    }

    public static bool SetEntry(string entry, string? data)
    {
        lock (FileLock)
        {
            if (!File.Exists(ConfigPath)) return false;
            var jsonFile = ReadConfig();
            jsonFile[entry] = data;
            // Replaced in one step, so that a crash cannot leave half a file.
            File.WriteAllText(ConfigPath + ".new", JsonConvert.SerializeObject(jsonFile, Formatting.Indented));
            File.Move(ConfigPath + ".new", ConfigPath, true);
            return true;
        }
    }
}

public class Utils
{
    public static readonly string Version = System.Version.TryParse(
        typeof(Utils).Assembly.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version, out var version)
        ? version.ToString(3)
        : "?";

    public static string LogFolder = Path.Combine(Config.FolderPath, "logs");
    public static string LogsPath = Path.Combine(LogFolder, $"{DateTime.Now:dd.MM.yyyy}.txt");
    public static bool LoggingEnabled = Config.GetEntry("logsEnabled") == "True";
    public static StreamWriter? LogObject;

    public static void Log(object data)
    {
        var text = data.ToString() ?? "null";
        Console.WriteLine(text);
        if (!LoggingEnabled) return;
        try
        {
            lock (LogFolder)
            {
                Directory.CreateDirectory(LogFolder);
                // Append, so that restarting the app does not erase what was logged earlier today.
                LogObject ??= new StreamWriter(new FileStream(LogsPath, FileMode.Append, FileAccess.Write,
                    FileShare.ReadWrite)) { AutoFlush = true };
                LogObject.WriteLine(text);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ObjectDisposedException)
        {
            Console.WriteLine(ex.Message);
        }
    }

    /// <summary>Reads the digits in a text as a number, limited to the given range.</summary>
    public static int ParseNumber(string? text, int min, int max, int fallback)
    {
        var digits = new string((text ?? "").Where(char.IsAsciiDigit).ToArray());
        if (digits.Length == 0) return fallback;
        // Too many digits to fit means that the number is above any maximum.
        return int.TryParse(digits, out var value) ? Math.Clamp(value, min, max) : max;
    }

    public static void Copy(string sourceDirectory, string targetDirectory)
    {
        var diSource = new DirectoryInfo(sourceDirectory);
        var diTarget = new DirectoryInfo(targetDirectory);
        CopyAll(diSource, diTarget);
    }

    public static void CopyAll(DirectoryInfo source, DirectoryInfo target)
    {
        Directory.CreateDirectory(target.FullName);

        // Copy each file into the new directory.
        foreach (var fi in source.GetFiles())
        {
            Console.WriteLine(@"Copying {0}\{1}", target.FullName, fi.Name);
            fi.CopyTo(Path.Combine(target.FullName, fi.Name), true);
        }

        // Copy each subdirectory using recursion.
        foreach (var diSourceSubDir in source.GetDirectories())
        {
            var nextTargetSubDir =
                target.CreateSubdirectory(diSourceSubDir.Name);
            CopyAll(diSourceSubDir, nextTargetSubDir);
        }
    }
}


public class Marketplace
{
    public static string API = "https://auto-draw.com/api/";
    private static readonly HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
    
    /// <param name="type">Can be either "theme" or "config"</param>
    public static async Task<JArray> List(string type)
    {
        var response = await client.GetStringAsync($"{API}list?page=1&filter={type}");
        return JObject.Parse(response)["items"] as JArray ?? new JArray();
    }

    /// <summary>Saves the theme to the themes folder and returns its path.</summary>
    public static async Task<string> Download(int id)
    {
        using var response = await client.GetAsync($"{API}download?id={id}");
        response.EnsureSuccessStatusCode();

        // The name comes from the server, so only keep the file name and only accept theme files.
        var name = Path.GetFileName(response.Content.Headers.ContentDisposition?.FileName?.Trim('"') ?? "");
        if (Path.GetExtension(name).ToLowerInvariant() is not (".axaml" or ".daxaml" or ".laxaml"))
            throw new InvalidDataException($"Unexpected theme file name: '{name}'");

        var path = Path.Combine(Config.ThemesPath, name);
        await File.WriteAllTextAsync(path, await response.Content.ReadAsStringAsync());
        return path;
    }
}
