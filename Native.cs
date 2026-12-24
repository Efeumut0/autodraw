using System;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace Autodraw;

/// <summary>The few Windows functions that Avalonia does not offer. On other systems they do nothing.</summary>
public static class Native
{
    private const uint GetRoot = 2;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X, Y;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(NativePoint point);

    [DllImport("user32.dll")]
    private static extern IntPtr GetAncestor(IntPtr window, uint flags);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool BringWindowToTop(IntPtr window);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);

    [DllImport("user32.dll")]
    private static extern bool AttachThreadInput(uint thread, uint toThread, bool attach);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr window);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr window, IntPtr context);

    [DllImport("gdi32.dll")]
    private static extern uint GetPixel(IntPtr context, int x, int y);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr context);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleBitmap(IntPtr context, int width, int height);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr context, IntPtr item);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr item);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr context);

    [DllImport("gdi32.dll")]
    private static extern bool BitBlt(IntPtr target, int x, int y, int width, int height, IntPtr source, int sourceX,
        int sourceY, uint operation);

    [DllImport("gdi32.dll")]
    private static extern int GetDIBits(IntPtr context, IntPtr bitmap, uint start, uint lines, [Out] uint[] pixels,
        ref BitmapInfo info, uint usage);

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfo
    {
        public int Size, Width, Height;
        public short Planes, BitCount;
        public int Compression, SizeImage, XPelsPerMeter, YPelsPerMeter, ColorsUsed, ColorsImportant, Colors;
    }

    /// <summary>Replaces the real screen in tests. Gets the left and top position, the width and the height.</summary>
    public static Func<int, int, int, int, uint[]?>? CaptureOverride;

    private static bool Available => RuntimeInformation.IsOSPlatform(OSPlatform.Windows) && Input.BackendOverride is null;

    /// <summary>The window in front, or zero if it is not known.</summary>
    public static IntPtr ForegroundWindow => Available ? GetForegroundWindow() : IntPtr.Zero;

    private static IntPtr WindowAt(Vector2 position)
    {
        var window = WindowFromPoint(new NativePoint { X = (int)position.X, Y = (int)position.Y });
        return window == IntPtr.Zero ? window : GetAncestor(window, GetRoot);
    }

    public static bool IsOwnWindow(Vector2 position)
    {
        if (!Available) return false;
        GetWindowThreadProcessId(WindowAt(position), out var process);
        return process == Environment.ProcessId;
    }

    /// <summary>
    ///     Brings the window at this position to the front without clicking on it. Returns the window, or zero if
    ///     Windows refused. In that case the first press of the drawing activates it.
    /// </summary>
    public static async Task<IntPtr> FocusWindowAt(Vector2 position)
    {
        if (!Available) return IntPtr.Zero;
        var window = WindowAt(position);
        if (window == IntPtr.Zero) return window;
        if (GetForegroundWindow() == window) return window;

        SetForegroundWindow(window);
        if (await IsForeground(window)) return window;

        // Windows only lets the program in front hand over the focus, so act on its behalf for a moment.
        var other = GetWindowThreadProcessId(GetForegroundWindow(), out _);
        var own = GetCurrentThreadId();
        var attached = other != 0 && other != own && AttachThreadInput(own, other, true);
        BringWindowToTop(window);
        SetForegroundWindow(window);
        if (attached) AttachThreadInput(own, other, false);

        return await IsForeground(window) ? window : IntPtr.Zero;
    }

    private static async Task<bool> IsForeground(IntPtr window)
    {
        var clock = Stopwatch.StartNew();
        while (GetForegroundWindow() != window)
        {
            if (clock.ElapsedMilliseconds > 200) return false;
            await Task.Delay(10).ConfigureAwait(false);
        }

        return true;
    }

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr window, int command);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool OpenClipboard(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool CloseClipboard();

    [DllImport("user32.dll")]
    private static extern IntPtr GetClipboardData(uint format);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GlobalLock(IntPtr memory);

    [DllImport("kernel32.dll")]
    private static extern bool GlobalUnlock(IntPtr memory);

    [DllImport("kernel32.dll")]
    private static extern nuint GlobalSize(IntPtr memory);

    /// <summary>Shows the window of an AutoDraw that is already running. False if there is none.</summary>
    public static bool FocusOtherInstance()
    {
        if (!OperatingSystem.IsWindows()) return false;
        const int restore = 9;
        using var own = Process.GetCurrentProcess();
        foreach (var other in Process.GetProcessesByName(own.ProcessName))
        {
            using (other)
            {
                if (other.Id == own.Id || other.MainWindowHandle == IntPtr.Zero) continue;
                if (IsIconic(other.MainWindowHandle)) ShowWindow(other.MainWindowHandle, restore);
                SetForegroundWindow(other.MainWindowHandle);
                return true;
            }
        }

        return false;
    }

    /// <summary>An image that was copied without a file, for example with the Print Screen key. Null if there is none.</summary>
    public static byte[]? ClipboardImage()
    {
        if (!OperatingSystem.IsWindows() || !OpenClipboard(IntPtr.Zero)) return null;
        const uint deviceIndependentBitmap = 8;
        try
        {
            var memory = GetClipboardData(deviceIndependentBitmap);
            if (memory == IntPtr.Zero) return null;
            var start = GlobalLock(memory);
            if (start == IntPtr.Zero) return null;
            try
            {
                var data = new byte[(int)GlobalSize(memory)];
                Marshal.Copy(start, data, 0, data.Length);
                return ImageTools.AddBitmapHeader(data);
            }
            finally
            {
                GlobalUnlock(memory);
            }
        }
        finally
        {
            CloseClipboard();
        }
    }

    /// <summary>What is on the screen in this area, or null if it cannot be read.</summary>
    public static uint[]? Capture(int left, int top, int width, int height)
    {
        if (CaptureOverride is not null) return CaptureOverride(left, top, width, height);
        if (!Available) return null;
        const uint sourceCopy = 0x00CC0020;
        var screen = GetDC(IntPtr.Zero);
        var memory = CreateCompatibleDC(screen);
        var bitmap = CreateCompatibleBitmap(screen, width, height);
        try
        {
            var old = SelectObject(memory, bitmap);
            var copied = BitBlt(memory, 0, 0, width, height, screen, left, top, sourceCopy);
            SelectObject(memory, old);
            if (!copied) return null;

            // A negative height means that the first line is the top one.
            var info = new BitmapInfo { Size = 40, Width = width, Height = -height, Planes = 1, BitCount = 32 };
            var pixels = new uint[width * height];
            return GetDIBits(screen, bitmap, 0, (uint)height, pixels, ref info, 0) == height ? pixels : null;
        }
        finally
        {
            DeleteObject(bitmap);
            DeleteDC(memory);
            ReleaseDC(IntPtr.Zero, screen);
        }
    }

    /// <summary>The colour on the screen as RRGGBB, or null if it cannot be read.</summary>
    public static string? ScreenColor(Vector2 position)
    {
        if (CaptureOverride?.Invoke((int)position.X, (int)position.Y, 1, 1) is { } pixel) return $"{pixel[0] & 0xFFFFFF:X6}";
        if (!Available) return null;
        var context = GetDC(IntPtr.Zero);
        var color = GetPixel(context, (int)position.X, (int)position.Y);
        ReleaseDC(IntPtr.Zero, context);
        return color == 0xFFFFFFFF ? null : $"{color & 0xFF:X2}{(color >> 8) & 0xFF:X2}{(color >> 16) & 0xFF:X2}";
    }
}
