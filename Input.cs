using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Avalonia;
using SharpHook;
using SharpHook.Native;
#if WINDOWS
using SimWinInput;
#endif

namespace Autodraw;

public interface IMouseBackend
{
    void Move(short x, short y);
    void Button(byte mouseType, bool down, short x, short y);
}

public class Input
{
    //// Variables

    private static readonly EventSimulator eventSim = new();
    private static readonly IMouseBackend uioBackend = new UioBackend();
#if WINDOWS
    private static readonly IMouseBackend defaultBackend = new WindowsBackend();
#else
    private static readonly IMouseBackend defaultBackend = uioBackend;
#endif

    // Runs on a background thread, so that it ends together with the app.
    public static TaskPoolGlobalHook taskHook = new(runAsyncOnBackgroundThread: true);
    public static Vector2 mousePos;
    public static PixelPoint primaryScreenBounds;

    /// <summary>Uses the cross-platform mouse simulation even on Windows.</summary>
    public static bool forceUio = Config.GetBool("forceAlternativeMouse", false);

    /// <summary>How many movements and clicks were sent.</summary>
    public static long Events { get; private set; }

    /// <summary>Replaces the real mouse when set, so that drawing can be tested without moving it.</summary>
    public static IMouseBackend? BackendOverride;

    /// <summary>Replaces the real keyboard in tests. Gets typed text, and pressed keys in square brackets.</summary>
    public static Action<string>? KeyboardOverride;

    private static IMouseBackend Backend => BackendOverride ?? (forceUio ? uioBackend : defaultBackend);

    //// Functions

    // Core

    public static void Start()
    {
        if (taskHook.IsRunning) return;
        if (taskHook.IsDisposed) return; // Avalonia Preview Fix.
        primaryScreenBounds = MainWindow.CurrentMainWindow?.Screens.Primary?.Bounds.TopLeft ?? default;

        taskHook.MouseMoved += (_, e) => UpdatePosition(e);
        taskHook.MouseDragged += (_, e) => UpdatePosition(e);

        taskHook.RunAsync();
    }

    private static void UpdatePosition(MouseHookEventArgs e)
    {
        // While drawing we already know where the mouse is, and late events would overwrite it with an old position.
        // While paused, the user has the mouse, and the next stroke starts from wherever they left it.
        if (Drawing.IsDrawing && !Drawing.IsPaused)
        {
            if (!e.IsEventSimulated) Drawing.OnUserMovedMouse();
            return;
        }

        mousePos = new Vector2(e.Data.X, e.Data.Y);
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            mousePos += new Vector2(primaryScreenBounds.X, primaryScreenBounds.Y);
    }

    // Movement

    public static void MoveTo(short x, short y)
    {
        Events++;
        Backend.Move(x, y);
        mousePos = new Vector2(x, y);
    }

    // Click Handling

    public static void SendClick(byte mouseType)
    {
        SendClickDown(mouseType);
        SendClickUp(mouseType);
    }

    public static void SendClickDown(byte mouseType)
    {
        Events++;
        Backend.Button(mouseType, true, (short)mousePos.X, (short)mousePos.Y);
    }

    public static void SendClickUp(byte mouseType)
    {
        Events++;
        Backend.Button(mouseType, false, (short)mousePos.X, (short)mousePos.Y);
    }

    public static void SendKeyDown(KeyCode keyCode)
    {
        if (KeyboardOverride is not null) KeyboardOverride($"[{Config.KeyName(keyCode)}]");
        else eventSim.SimulateKeyPress(keyCode);
    }

    public static void SendKeyUp(KeyCode keyCode)
    {
        if (KeyboardOverride is null) eventSim.SimulateKeyRelease(keyCode);
    }

    public static void SendText(string text)
    {
        if (KeyboardOverride is not null) KeyboardOverride(text);
        else eventSim.SimulateTextEntry(text);
    }

    public static class MouseTypes
    {
        public const byte MouseLeft = 1;
        public const byte MouseRight = 2;
    }

    private class UioBackend : IMouseBackend
    {
        public void Move(short x, short y)
        {
            eventSim.SimulateMouseMovement(x, y);
        }

        public void Button(byte mouseType, bool down, short x, short y)
        {
            var button = mouseType == MouseTypes.MouseLeft ? MouseButton.Button1 : MouseButton.Button2;
            if (down) eventSim.SimulateMousePress(button);
            else eventSim.SimulateMouseRelease(button);
        }
    }

#if WINDOWS
    private class WindowsBackend : IMouseBackend
    {
        public void Move(short x, short y)
        {
            SimMouse.Act(SimMouse.Action.MoveOnly, x, y);
        }

        public void Button(byte mouseType, bool down, short x, short y)
        {
            SimMouse.Act((mouseType == MouseTypes.MouseLeft, down) switch
            {
                (true, true) => SimMouse.Action.LeftButtonDown,
                (true, false) => SimMouse.Action.LeftButtonUp,
                (false, true) => SimMouse.Action.RightButtonDown,
                (false, false) => SimMouse.Action.RightButtonUp
            }, x, y);
        }
    }
#endif
}
