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

    /// <summary>The colour on the screen as RRGGBB, or null if it cannot be read.</summary>
    public static string? ScreenColor(Vector2 position)
    {
        if (!Available) return null;
        var context = GetDC(IntPtr.Zero);
        var color = GetPixel(context, (int)position.X, (int)position.Y);
        ReleaseDC(IntPtr.Zero, context);
        return color == 0xFFFFFFFF ? null : $"{color & 0xFF:X2}{(color >> 8) & 0xFF:X2}{(color >> 16) & 0xFF:X2}";
    }
}
