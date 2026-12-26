using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Autodraw;

public enum UpdateState
{
    None,
    Checking,
    UpToDate,
    Downloading,
    Ready,
    Failed
}

/// <summary>
///     Downloads new releases from GitHub. The files are only replaced after all windows are closed: Windows does not
///     allow overwriting a running program, but it can be moved out of the way.
/// </summary>
public static class Updater
{
    private const string Entry = "autoUpdate", FailedEntry = "updateFailed", UpdatedEntry = "updatedFrom";
    private const string PackageEnd = "win-x64.zip";
    private const long MaxDownload = 500L << 20;
    private static readonly TimeSpan Interval = TimeSpan.FromHours(4), RetryInterval = TimeSpan.FromMinutes(15);

    /// <summary>Where the newest release is described. Set in Autodraw.csproj.</summary>
    internal static string Address = typeof(Updater).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
        .FirstOrDefault(data => data.Key == "UpdateAddress")?.Value ?? "";

    internal static string ProgramPath = Environment.ProcessPath ?? "";
    internal static Version Current = Version.TryParse(Utils.Version, out var version) ? version : new Version(0, 0, 0);

    private static readonly HttpClient Client = NewClient();
    private static CancellationTokenSource? _running;
    private static DispatcherTimer? _timer;
    private static Task _cleaning = Task.CompletedTask;
    private static bool _enabled = Config.GetBool(Entry, true);
    private static bool _askedFor;

    /// <summary>Raised on the UI thread when something below changed.</summary>
    public static event Action? Changed;

    public static UpdateState State { get; private set; }

    /// <summary>The version that is being downloaded or is ready, for example "2.3.1".</summary>
    public static string NewVersion { get; private set; } = "";

    public static int Percent { get; private set; }
    public static string Error { get; private set; } = "";

    /// <summary>The page of the release, for reading what is new.</summary>
    public static string PageOf(string number)
    {
        return $"https://github.com/Efeumut0/autodraw/releases/tag/v{number}";
    }

    private static string ProgramFolder => Path.GetDirectoryName(ProgramPath) ?? "";

    // Next to the program, because files can only be moved within the same drive without copying them.
    private static string WorkFolder => Path.Combine(ProgramFolder, ".update");
    private static string NewFolder => Path.Combine(WorkFolder, "new");
    private static string OldFolder => Path.Combine(WorkFolder, "old");

    public static bool Enabled
    {
        get => _enabled;
        set
        {
            if (_enabled == value) return;
            _enabled = value;
            Config.SetEntry(Entry, value.ToString());
            if (value) _ = Check(false);
            else if (!_askedFor) _running?.Cancel();
        }
    }

    /// <summary>False for a copy that was just built from the source, which a release must not replace.</summary>
    public static bool IsSupported
    {
        get
        {
            if (!OperatingSystem.IsWindows() || Address == "" || !File.Exists(ProgramPath) ||
                Path.GetFileNameWithoutExtension(ProgramPath).Equals("dotnet", StringComparison.OrdinalIgnoreCase)) return false;
            for (var folder = new DirectoryInfo(ProgramFolder); folder is not null; folder = folder.Parent)
                if (File.Exists(Path.Combine(folder.FullName, "Autodraw.csproj")))
                    return false;
            return true;
        }
    }

    private static HttpClient NewClient()
    {
        var client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("AutoDraw");
        return client;
    }

    /// <summary>Looks for a new version now and every few hours, and removes what the last update left behind.</summary>
    /// <returns>The version from before, if the program was just updated.</returns>
    public static string? Start()
    {
        _cleaning = Task.Run(CleanUp);
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += async (_, _) =>
        {
            _timer.Interval = Interval;
            if (!Enabled || State is UpdateState.Ready) return;
            await Check(false);
            if (State == UpdateState.Failed) _timer.Interval = RetryInterval;
        };
        _timer.Start();

        var before = Config.GetEntry(UpdatedEntry);
        if (before is null) return null;
        Config.SetEntry(UpdatedEntry, null);
        return Version.TryParse(before, out var old) && old < Current ? before : null;
    }

    /// <summary>The user wants the version that is ready, whatever the setting says.</summary>
    public static void Accept()
    {
        _askedFor = true;
    }

    private static void Set(UpdateState state)
    {
        State = state;
        Dispatcher.UIThread.Post(() => Changed?.Invoke());
    }

    /// <summary>Downloads the newest release if it is newer than this program.</summary>
    /// <param name="askedFor">True if the user pressed the button. That works even while the automatic updates are off.</param>
    public static async Task Check(bool askedFor)
    {
        if (State is UpdateState.Checking or UpdateState.Downloading or UpdateState.Ready)
        {
            _askedFor |= askedFor;
            return;
        }

        if (!IsSupported)
        {
            if (!askedFor) return;
            Error = Loc.Get("UpdateFromSource");
            Set(UpdateState.Failed);
            return;
        }

        _askedFor = askedFor;
        using var running = _running = new CancellationTokenSource();
        try
        {
            Set(UpdateState.Checking);
            await _cleaning;
            var found = await Task.Run(() => FindUpdate(askedFor, running.Token));
            if (found is null)
            {
                Set(UpdateState.UpToDate);
                return;
            }

            NewVersion = found.Version.ToString(3);
            Percent = 0;
            Set(UpdateState.Downloading);
            await Task.Run(() => Prepare(found, running.Token));
            Set(UpdateState.Ready);
        }
        catch (OperationCanceledException) when (running.IsCancellationRequested)
        {
            Set(UpdateState.None);
        }
        catch (Exception ex)
        {
            Utils.Log(ex);
            Error = ex switch
            {
                UnauthorizedAccessException => Loc.Get("UpdateNoAccess", ProgramFolder),
                HttpRequestException or OperationCanceledException => Loc.Get("UpdateNoConnection"),
                _ => ex.Message
            };
            Set(UpdateState.Failed);
        }
        finally
        {
            _running = null;
        }
    }

    internal record Release(Version Version, Uri Package, long Size, string? Hash);

    /// <summary>Accepts "v2.3.1" and "2.3.1". Anything else is not a normal release.</summary>
    internal static Version? ParseVersion(string? tag)
    {
        return Version.TryParse(tag?.TrimStart('v', 'V'), out var number) && number is { Build: >= 0, Revision: -1 } ? number : null;
    }

    private static async Task<Release?> FindUpdate(bool askedFor, CancellationToken cancel)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(TimeSpan.FromSeconds(30));
        using var response = await Client.GetAsync(Address, limit.Token);
        // There is no release at all.
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();

        JObject release;
        try
        {
            release = JObject.Parse(await response.Content.ReadAsStringAsync(limit.Token));
        }
        catch (JsonException ex)
        {
            // For example the sign-in page of a public network.
            throw new HttpRequestException(ex.Message, ex);
        }

        var version = ParseVersion((string?)release["tag_name"]);
        if (version is null || version <= Current) return null;
        // A version that could not be installed would be downloaded again and again.
        if (!askedFor && Config.GetEntry(FailedEntry) == version.ToString(3))
            throw new InvalidOperationException(Loc.Get("UpdateNotInstalled", version.ToString(3)));

        // A release that was made by hand has no program until the build is finished.
        var package = release["assets"]?.FirstOrDefault(asset =>
            ((string?)asset["name"])?.EndsWith(PackageEnd, StringComparison.OrdinalIgnoreCase) == true && (string?)asset["state"] is null or "uploaded");
        if (package is null || !Uri.TryCreate((string?)package["browser_download_url"], UriKind.Absolute, out var address)) return null;
        if (address.Scheme != new Uri(Address).Scheme) throw new InvalidDataException(Loc.Get("UpdateDamaged"));

        var hash = (string?)package["digest"];
        return new Release(version, address, (long?)package["size"] ?? 0, hash?.StartsWith("sha256:") == true ? hash[7..] : null);
    }

    /// <summary>Downloads, checks and unpacks a release, so that only moving the files is left.</summary>
    private static async Task Prepare(Release release, CancellationToken cancel)
    {
        DeleteFolder(WorkFolder);
        Directory.CreateDirectory(WorkFolder).Attributes |= FileAttributes.Hidden;
        try
        {
            var package = Path.Combine(WorkFolder, "package.zip");
            await Download(release, package, cancel);
            Unpack(package, NewFolder, cancel);
            File.Delete(package);

            // Otherwise the new program would find the same release again.
            var program = Path.Combine(NewFolder, "Autodraw.exe");
            if (!File.Exists(program) || !Version.TryParse(FileVersionInfo.GetVersionInfo(program).FileVersion, out var version) ||
                version.ToString(3) != release.Version.ToString(3)) throw new InvalidDataException(Loc.Get("UpdateDamaged"));
        }
        catch
        {
            DeleteFolder(WorkFolder);
            throw;
        }
    }

    private static async Task Download(Release release, string path, CancellationToken cancel)
    {
        // A connection that says nothing for this long is dead.
        var silence = TimeSpan.FromSeconds(30);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(silence);
        using var response = await Client.GetAsync(release.Package, HttpCompletionOption.ResponseHeadersRead, limit.Token);
        response.EnsureSuccessStatusCode();

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var size = release.Size > 0 ? release.Size : response.Content.Headers.ContentLength ?? 0;
        long done = 0;
        await using (var source = await response.Content.ReadAsStreamAsync(limit.Token))
        await using (var target = File.Create(path))
        {
            var buffer = new byte[1 << 17];
            int count;
            while ((count = await source.ReadAsync(buffer, limit.Token)) > 0)
            {
                limit.CancelAfter(silence);
                done += count;
                if (done > MaxDownload) throw new InvalidDataException(Loc.Get("UpdateDamaged"));
                hash.AppendData(buffer, 0, count);
                await target.WriteAsync(buffer.AsMemory(0, count), limit.Token);

                var percent = size > 0 ? (int)Math.Min(100, done * 100 / size) : 0;
                if (percent == Percent) continue;
                Percent = percent;
                Set(UpdateState.Downloading);
            }
        }

        if (size > 0 && done != size || release.Hash is not null &&
            !Convert.ToHexString(hash.GetHashAndReset()).Equals(release.Hash, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(Loc.Get("UpdateDamaged"));
    }

    /// <summary>Unpacks everything inside the one folder that a release contains.</summary>
    internal static void Unpack(string package, string folder, CancellationToken cancel)
    {
        var root = Path.GetFullPath(folder) + Path.DirectorySeparatorChar;
        using var archive = ZipFile.OpenRead(package);
        foreach (var entry in archive.Entries)
        {
            cancel.ThrowIfCancellationRequested();
            var name = entry.FullName.Replace('\\', '/');
            var inside = name[(name.IndexOf('/') + 1)..];
            if (inside == "" || inside.EndsWith('/')) continue;
            var path = Path.GetFullPath(Path.Combine(root, inside));
            if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException(Loc.Get("UpdateDamaged"));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            entry.ExtractToFile(path, true);
        }
    }

    /// <summary>Replaces the program if a new version is ready. Called after all windows are closed.</summary>
    /// <returns>True if the new version is in place.</returns>
    public static bool InstallIfReady()
    {
        if (State != UpdateState.Ready || !Enabled && !_askedFor) return false;
        State = UpdateState.None;
        try
        {
            Install();
            Config.SetEntry(UpdatedEntry, Current.ToString(3));
            Config.SetEntry(FailedEntry, null);
            return true;
        }
        catch (Exception ex)
        {
            Utils.Log(ex);
            Config.SetEntry(FailedEntry, NewVersion);
            return false;
        }
    }

    /// <summary>Moves the new files into place. If one of them cannot be moved, everything is put back.</summary>
    private static void Install()
    {
        var moved = new List<(string From, string To)>();

        void Move(string from, string to)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Move(from, to);
            moved.Add((from, to));
        }

        try
        {
            // The program itself comes last, so that it only starts with files that fit.
            foreach (var file in Directory.GetFiles(NewFolder, "*", SearchOption.AllDirectories)
                         .OrderBy(file => Path.GetFileName(file).Equals("Autodraw.exe", StringComparison.OrdinalIgnoreCase)))
            {
                var name = Path.GetRelativePath(NewFolder, file);
                // The user may have renamed the program.
                var target = name.Equals("Autodraw.exe", StringComparison.OrdinalIgnoreCase) ? ProgramPath : Path.Combine(ProgramFolder, name);
                if (File.Exists(target)) Move(target, Path.Combine(OldFolder, name));
                Move(file, target);
            }
        }
        catch
        {
            foreach (var (from, to) in Enumerable.Reverse(moved)) File.Move(to, from);
            throw;
        }
    }

    /// <summary>Starts the program again with the same arguments.</summary>
    public static void StartAgain(string[] arguments)
    {
        Process.Start(new ProcessStartInfo(ProgramPath, arguments) { WorkingDirectory = ProgramFolder })?.Dispose();
    }

    /// <summary>Deletes the previous version. It can still be closing, so this waits for it.</summary>
    private static async Task CleanUp()
    {
        for (var i = 0; i < 20 && IsSupported && Directory.Exists(WorkFolder); i++)
        {
            try
            {
                DeleteFolder(WorkFolder);
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                await Task.Delay(500);
            }
        }
    }

    private static void DeleteFolder(string folder)
    {
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
    }
}
