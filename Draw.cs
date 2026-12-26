using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Threading;
using SharpHook;
using SharpHook.Native;
using SkiaSharp;

namespace Autodraw;

/// <summary>A mouse or keyboard step that runs once, before the image is drawn.</summary>
public class InputAction
{
    public enum ActionType
    {
        LeftClick,
        RightClick,
        MoveTo,
        WriteString,
        KeyDown,
        KeyUp
    }

    public const int DefaultDelay = 100;

    public ActionType Action { get; }
    public Vector2? Position { get; }
    public string? Data { get; }

    /// <summary>Milliseconds to wait after the action.</summary>
    public int Delay { get; init; } = DefaultDelay;

    /// <summary>Mouse travel speed in pixels per second. 0 moves instantly.</summary>
    public int Speed { get; init; }

    public InputAction(ActionType action, object? data = null)
    {
        Action = action;
        Position = data as Vector2?;
        Data = data as string;
    }

    public async Task PerformAction(string colorHex)
    {
        if (Position is { } target)
        {
            if (Speed > 0)
            {
                var from = Input.mousePos;
                var duration = Vector2.Distance(from, target) / Speed;
                var clock = Stopwatch.StartNew();
                while (Drawing.IsDrawing && clock.Elapsed.TotalSeconds < duration)
                {
                    var at = Vector2.Lerp(from, target, (float)(clock.Elapsed.TotalSeconds / duration));
                    Input.MoveTo((short)at.X, (short)at.Y);
                    await Drawing.NOP(20000);
                }

                if (!Drawing.IsDrawing) return;
            }

            Input.MoveTo((short)target.X, (short)target.Y);
        }

        switch (Action)
        {
            case ActionType.LeftClick:
                Input.SendClick(Input.MouseTypes.MouseLeft);
                break;
            case ActionType.RightClick:
                Input.SendClick(Input.MouseTypes.MouseRight);
                break;
            case ActionType.WriteString:
                if (!string.IsNullOrEmpty(Data)) Input.SendText(Data.Replace("{colorHex}", colorHex));
                break;
            case ActionType.KeyDown:
                if (Enum.TryParse(Data, true, out KeyCode down)) Input.SendKeyDown(down);
                break;
            case ActionType.KeyUp:
                if (Enum.TryParse(Data, true, out KeyCode up)) Input.SendKeyUp(up);
                break;
        }

        await Drawing.NOP(Delay * 10_000L);
    }
}

/// <summary>A drawing that was stopped before it was complete. It can be continued from the same place.</summary>
public class UnfinishedDrawing
{
    public required SKBitmap Image { get; init; }
    public required string ColorHex { get; init; }
    public required DrawPlan Plan { get; init; }
    public List<List<PathPoint>> Strokes => Plan.Strokes;
    public Vector2 Position { get; set; }
    public PlanOptions Options { get; init; } = new();

    /// <summary>The canvas before the first stroke. Null if it is not needed, or not known anymore.</summary>
    public uint[]? Before { get; set; }

    // The next pixel to draw.
    public int Stroke { get; set; }
    public int Point { get; set; }

    public int Percentage
    {
        get
        {
            var total = Strokes.Sum(stroke => (long)stroke.Count);
            var done = Strokes.Take(Stroke).Sum(stroke => (long)stroke.Count) + Point;
            return total == 0 ? 0 : (int)(done * 100 / total);
        }
    }
}

/// <summary>How lines are drawn in a game that needs something special.</summary>
public class GameMode
{
    /// <summary>Release and press the button again after this many pixels of a line. 0 never does it.</summary>
    public int SplitEvery { get; set; }

    /// <summary>Milliseconds that every line takes at least.</summary>
    public int ShortestLine { get; set; }

    /// <summary>The longest distance between two points, see <see cref="PlanOptions.Spacing" />.</summary>
    public int Spacing { get; set; } = 1;
}

public static class Drawing
{
    /// <summary>Pixels drawn again when continuing, in case the target app missed the last ones.</summary>
    private const int ResumeOverlap = 10;

    /// <summary>The last drawing if it was stopped, otherwise null.</summary>
    public static UnfinishedDrawing? Unfinished { get; private set; }

    /// <summary>Raised on the UI thread when a drawing has ended.</summary>
    public static event Action? Ended;

    /// <summary>Wait after each pixel, in units of 100 nanoseconds.</summary>
    public static int Interval = 10000;

    /// <summary>Total wait around each separate stroke, in milliseconds.</summary>
    public static int ClickDelay = 1000;

    /// <summary>One of the constants in <see cref="PlanOptions" />.</summary>
    public static byte ChosenAlgorithm = 0;

    public static bool NoRescan = Config.GetBool("noRescan", false);
    public static bool ShowPopup = Config.GetBool("showPopup", true);
    public static bool FreeDraw2 = false;

    /// <summary>The settings for the game Koleative, see <see cref="Autodraw.Koleative" />.</summary>
    public static bool Koleative = false;

    public static readonly GameMode FreeDrawMode = new() { SplitEvery = 10_000, ShortestLine = 1000 };
    // The game connects the points itself, and its server refuses too many messages at once.
    public static readonly GameMode KoleativeMode = new() { SplitEvery = 5000, ShortestLine = 100, Spacing = 4 };

    /// <summary>The mode that is switched on, or null.</summary>
    public static GameMode? Mode => FreeDraw2 ? FreeDrawMode : Koleative ? KoleativeMode : null;
    public static bool PauseOnMouseMove = Config.GetBool("pauseOnMouseMove", true);
    public static bool PauseOnWindowChange = Config.GetBool("pauseOnWindowChange", true);

    /// <summary>Milliseconds that the button is held for the paint bucket. A game can miss a shorter click.</summary>
    public const int FillHold = 40;

    /// <summary>Milliseconds for replacing the text in the box for the colour code.</summary>
    public const int TypeTime = 300;

    /// <summary>A crash loses at most this many milliseconds of progress.</summary>
    private const int SaveProgressEvery = 3000;

    // Typed codes must not be taken for the shortcut keys of the user.
    private static long _ignoreKeysUntil;

    // The user has to move the mouse this many times in a row. A bump of the table is shorter.
    private const int MovesToPause = 8;
    private const int MovesWithin = 250;

    private static readonly object MoveLock = new();
    private static long _firstMove;
    private static int _moves;
    private static string _pauseReason = "";
    private static IntPtr _targetWindow;

    public static volatile bool IsDrawing;
    public static volatile bool SkipRescan;
    public static volatile bool IsPaused;

    public static Vector2 LastPos = Config.Preview_LastLockPos;

    private static DrawDataDisplay? _dataDisplay;

    /// <summary>Milliseconds that were spent waiting on purpose, see <see cref="DrawTimer" />.</summary>
    public static double Waited { get; private set; }

    /// <summary>Waits for the given number of 100 nanosecond ticks. Ends early if drawing is stopped.</summary>
    public static async Task NOP(long durationTicks)
    {
        if (durationTicks > 0) Waited += durationTicks / 10_000d;
        var clock = Stopwatch.StartNew();
        while (IsDrawing)
        {
            var left = durationTicks - clock.Elapsed.Ticks;
            if (left <= 0) return;
            // Task.Delay can overshoot by ~16ms, so only use it when there is enough time left.
            if (left > 200_000) await Task.Delay(1);
        }
    }

    public static void Halt()
    {
        IsDrawing = false;
    }

    private static void Pause(string reasonKey)
    {
        if (!IsDrawing || IsPaused) return;
        _pauseReason = reasonKey;
        IsPaused = true;
    }

    /// <summary>Called for every movement of the real mouse while drawing, not for the simulated ones.</summary>
    public static void OnUserMovedMouse()
    {
        if (!PauseOnMouseMove || !IsDrawing || IsPaused) return;
        lock (MoveLock)
        {
            var now = Environment.TickCount64;
            if (now - _firstMove > MovesWithin)
            {
                _firstMove = now;
                _moves = 0;
            }

            if (++_moves < MovesToPause) return;
            _moves = 0;
            Pause("PausedByMouse");
        }
    }

    /// <summary>Milliseconds for selecting a colour or a tool with one click.</summary>
    public static int ToolClickTime(int delay)
    {
        return 100 + delay;
    }

    /// <summary>Looks for a drawing that was not finished when the app was closed. Plans it in the background.</summary>
    public static async Task LoadUnfinished()
    {
        if (Unfinished is not null) return;
        var loaded = await Task.Run(UnfinishedStore.Load);
        if (loaded is not null && Unfinished is null && !IsDrawing) Unfinished = loaded;
    }

    private static bool IsOwnKey(KeyboardHookEventArgs e)
    {
        return e.IsEventSimulated && Environment.TickCount64 < _ignoreKeysUntil;
    }

    private static void OnKeyPressed(object? sender, KeyboardHookEventArgs e)
    {
        if (IsOwnKey(e)) return;
        if (e.Data.KeyCode == Config.Keybind_SkipRescan) SkipRescan = true;
    }

    private static void OnKeyReleased(object? sender, KeyboardHookEventArgs e)
    {
        if (IsOwnKey(e)) return;
        if (e.Data.KeyCode == Config.Keybind_StopDrawing) Halt();
        if (e.Data.KeyCode == Config.Keybind_SkipRescan) SkipRescan = false;
        if (e.Data.KeyCode == Config.Keybind_PauseDrawing)
        {
            if (IsPaused) IsPaused = false;
            else Pause("PausedByKey");
        }
    }

    private static void ShowStatus(string text)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (_dataDisplay is not null) _dataDisplay.DataDisplayText.Text = text;
        });
    }

    /// <summary>Draws in the background. The bitmap is disposed when the drawing has ended.</summary>
    public static Task Start(SKBitmap bitmap, Vector2 position, IReadOnlyList<InputAction> actions, string colorHex,
        UnfinishedDrawing? resume = null, PlanOptions? options = null)
    {
        return Task.Run(async () =>
        {
            try
            {
                await Draw(bitmap, position, actions, colorHex, resume, options);
            }
            catch (Exception ex)
            {
                App.ReportError(ex);
            }
            finally
            {
                bitmap.Dispose();
            }
        });
    }

    /// <returns>True if the image was drawn completely, false if it was stopped.</returns>
    public static async Task<bool> Draw(SKBitmap bitmap, Vector2 position, IReadOnlyList<InputAction>? actions = null,
        string colorHex = "000000", UnfinishedDrawing? resume = null, PlanOptions? options = null)
    {
        if (IsDrawing) return false;
        IsDrawing = true;
        IsPaused = false;
        SkipRescan = false;
        _targetWindow = IntPtr.Zero;
        LastPos = position;

        Input.taskHook.KeyPressed += OnKeyPressed;
        Input.taskHook.KeyReleased += OnKeyReleased;

        var completed = false;
        try
        {
            Dispatcher.UIThread.Invoke(() =>
            {
                _dataDisplay = new DrawDataDisplay();
                _dataDisplay.PlaceNextTo(new PixelRect((int)position.X, (int)position.Y, bitmap.Width, bitmap.Height));
                _dataDisplay.Show();
            });

            if (resume is null)
            {
                ShowStatus(Loc.Get("StatusPlanning"));
                options ??= new PlanOptions { Algorithm = ChosenAlgorithm, NoRetrace = NoRescan };
                var plan = DrawPlan.Create(bitmap, options, () => !IsDrawing);
                // A plan that was cancelled is not complete, so it must not be kept.
                if (IsDrawing) resume = 
                    new UnfinishedDrawing { Image = bitmap.Copy(), ColorHex = colorHex, Plan = plan, Options = options };
            }

            if (IsDrawing && resume is not null)
            {
                await FocusTarget(resume, position);

                foreach (var action in actions ?? Array.Empty<InputAction>())
                {
                    if (!IsDrawing) break;
                    await action.PerformAction(colorHex);
                }
            }

            if (IsDrawing && resume is not null)
            {
                // Another place on the screen cannot be compared with the old picture of it.
                if (resume.Position != position) resume.Before = null;
                resume.Position = position;
                if (resume.Options.Repair && resume is { Stroke: 0, Point: 0 }) resume.Before = Capture(resume);
                Unfinished = resume;
                UnfinishedStore.Save(resume);
                await DrawStrokes(resume, position);
                if (IsDrawing && resume.Before is not null) await DrawMissed(resume, position);
            }

            completed = IsDrawing;
            if (completed) Unfinished = null;
            if (completed) UnfinishedStore.Delete();
            else if (Unfinished is not null) UnfinishedStore.SaveProgress(Unfinished);
        }
        finally
        {
            Input.taskHook.KeyPressed -= OnKeyPressed;
            Input.taskHook.KeyReleased -= OnKeyReleased;
            IsDrawing = false;
            IsPaused = false;

            Dispatcher.UIThread.Post(() =>
            {
                _dataDisplay?.Close();
                _dataDisplay = null;
                Ended?.Invoke();
                if (completed && ShowPopup)
                    new MessageBox().ShowMessageBox(Loc.Get("DrawingFinishedTitle"), Loc.Get("DrawingFinished"));
            });
        }

        return completed;
    }

    /// <summary>Brings the window that will be drawn on to the front, without leaving a dot on the canvas.</summary>
    private static async Task FocusTarget(UnfinishedDrawing drawing, Vector2 origin)
    {
        if (drawing.Stroke >= drawing.Strokes.Count) return;
        var next = drawing.Strokes[drawing.Stroke][0];
        _targetWindow = await Native.FocusWindowAt(origin + new Vector2(next.X, next.Y));
    }

    private static uint[]? Capture(UnfinishedDrawing drawing)
    {
        return Native.Capture((int)drawing.Position.X, (int)drawing.Position.Y, drawing.Image.Width, drawing.Image.Height);
    }

    /// <summary>Compares the canvas with the one from before drawing, and draws once more what did not change.</summary>
    private static async Task DrawMissed(UnfinishedDrawing drawing, Vector2 origin)
    {
        ShowStatus(Loc.Get("StatusRepair"));
        // Games show the brush under the mouse, which must not be in the picture.
        Input.MoveTo((short)Math.Max(0, origin.X - 12), (short)Math.Max(0, origin.Y - 12));
        await NOP(4_000_000);
        CheckWindow();
        if (!IsDrawing || IsPaused || Capture(drawing) is not { } after) return;

        var options = drawing.Options.WithoutBucket();
        using var missed = ImageTools.FindMissed(drawing.Image, drawing.Before!, after, options.Palette is not null, options.BrushSize);
        if (missed is null) return;
        var plan = DrawPlan.Create(missed, options, () => !IsDrawing);
        if (!IsDrawing || plan.Strokes.Count == 0) return;

        var repair = new UnfinishedDrawing
        {
            Image = missed.Copy(), ColorHex = drawing.ColorHex, Plan = plan, Options = options, Position = origin
        };
        Unfinished = repair;
        UnfinishedStore.Save(repair);
        await DrawStrokes(repair, origin);
    }

    private static async Task DrawStrokes(UnfinishedDrawing drawing, Vector2 origin)
    {
        var strokes = drawing.Strokes;
        var mode = Mode;
        var timer = new DrawTimer(drawing.Plan, DrawSpeed.Current);
        var statusClock = Stopwatch.StartNew();
        var saveClock = Stopwatch.StartNew();
        var penDown = false;
        DrawTool? tool = null;

        // Shown by the clock and not by the loop below, which can wait for a while between two pixels.
        void ShowProgress()
        {
            if (IsPaused)
            {
                ShowStatus(Loc.Get("StatusPaused", Loc.Get(_pauseReason),
                    Config.KeyName(Config.Keybind_ContinueDrawing), Config.KeyName(Config.Keybind_StopDrawing)));
                return;
            }

            var s = Math.Min(drawing.Stroke, strokes.Count - 1);
            if (s >= 0) ShowStatus(Loc.Get("StatusDrawing", Math.Min(drawing.Point + 1, strokes[s].Count), strokes[s].Count, s + 1, strokes.Count, Loc.Duration(timer.Left)));
        }

        void PenDown()
        {
            Input.SendClickDown(Input.MouseTypes.MouseLeft);
            penDown = true;
        }

        void PenUp()
        {
            if (penDown) Input.SendClickUp(Input.MouseTypes.MouseLeft);
            penDown = false;
        }

        // Selects the tool and goes to the pixel. Starts over if drawing was paused on the way.
        async Task Approach(DrawTool? wanted, short x, short y)
        {
            do
            {
                if (IsPaused)
                {
                    PenUp();
                    var pause = Stopwatch.StartNew();
                    while (IsPaused && IsDrawing) await Task.Delay(20);
                    if (!IsDrawing) return;
                    await FocusTarget(drawing, origin);
                    timer.Skip(pause.Elapsed.TotalMilliseconds);
                    tool = null; // Another colour can be selected by now.
                }

                if (wanted is not null && wanted != tool)
                {
                    await SelectTool(tool, wanted, drawing.Plan);
                    if (!IsPaused) tool = wanted;
                }

                if (!IsPaused) await ApproachStroke(x, y);
            } while (IsPaused && IsDrawing);
        }

        if (drawing.Stroke < strokes.Count) timer.Update(drawing.Stroke, 0, 0, null);
        using var display = new Timer(_ => ShowProgress(), null, 0, 50);
        try
        {
            for (var s = drawing.Stroke; s < strokes.Count && IsDrawing; s++)
            {
                var stroke = strokes[s];
                var strokeClock = Stopwatch.StartNew();
                var first = Math.Max(0, drawing.Point - ResumeOverlap);
                var pixels = 0;
                var (waitsLeft, eventsLeft, _) = drawing.Plan.WorkOf(s);
                for (var i = 0; i < first; i++) CountDone(stroke[i]);

                void CountDone(PathPoint done)
                {
                    var (waits, events) = DrawPlan.WorkOf(done);
                    waitsLeft -= waits;
                    eventsLeft -= events;
                }

                for (var i = first; i < stroke.Count && IsDrawing; i++)
                {
                    drawing.Point = i;
                    var point = stroke[i];
                    var x = (short)(point.X + origin.X);
                    var y = (short)(point.Y + origin.Y);

                    if (i == first || statusClock.ElapsedMilliseconds > 100)
                    {
                        statusClock.Restart();
                        // Continuing in the middle of a stroke is an exception that corrects itself.
                        timer.Update(s, waitsLeft, eventsLeft, i == 0 ? null : strokeClock.Elapsed.TotalMilliseconds);
                        CheckWindow();
                        if (saveClock.ElapsedMilliseconds > SaveProgressEvery)
                        {
                            UnfinishedStore.SaveProgress(drawing);
                            saveClock.Restart();
                        }
                    }

                    if (i == first || IsPaused)
                    {
                        await Approach(drawing.Plan.Tools[s], x, y);
                        if (!IsDrawing) break;
                        PenDown();
                    }
                    else if (point.Step == PathStep.Jump || (point.Step == PathStep.Retrace && SkipRescan))
                    {
                        PenUp();
                    }
                    else if (mode is { SplitEvery: > 0 } && penDown && pixels >= mode.SplitEvery)
                    {
                        // Some games stop registering very long lines.
                        PenUp();
                        PenDown();
                        pixels = 0;
                    }

                    if (i > first) pixels += Math.Max(Math.Abs(point.X - stroke[i - 1].X), Math.Abs(point.Y - stroke[i - 1].Y));

                    CountDone(point);
                    if (point.Step == PathStep.Retrace && !penDown) continue;

                    // Only the game Koleative gets the human-like movement, and only when a level is set.
                    if (Koleative && HumanMouse.On) await HumanMouse.DrawTo(new Vector2(x, y), Interval);
                    else
                    {
                        Input.MoveTo(x, y);
                        await NOP(Interval);
                    }

                    if (point.Step == PathStep.Fill) await NOP(FillHold * 10_000L);
                    if (penDown || !IsDrawing) continue;

                    PenDown();
                    await NOP(Interval);
                }

                PenUp();

                if (IsDrawing)
                {
                    drawing.Stroke = s + 1;
                    drawing.Point = 0;
                }

                if (mode is not null) await NOP((mode.ShortestLine - strokeClock.ElapsedMilliseconds) * 10_000);
                await NOP(ClickDelay * 2500L);
            }
        }
        finally
        {
            PenUp();
            timer.Save();
        }
    }

    /// <summary>Pauses when another window came to the front, so that nothing is drawn on it.</summary>
    private static void CheckWindow()
    {
        if (!PauseOnWindowChange || _targetWindow == IntPtr.Zero) return;
        var front = Native.ForegroundWindow;
        // There is no window in front for a moment while the focus changes.
        if (front != IntPtr.Zero && front != _targetWindow) Pause("PausedByWindow");
    }

    private static async Task SelectTool(DrawTool? from, DrawTool to, DrawPlan plan)
    {
        var delay = plan.ToolDelay;
        if (to.Tool is { } button && button != from?.Tool) await ClickTool(button, delay);
        if (to.Color is { } color) await ClickTool(color, delay);
        if (plan.TypesColor(from, to)) await TypeColor(plan.Entry!, to.Hex, delay);
    }

    /// <summary>Replaces the text in the box for the colour code.</summary>
    private static async Task TypeColor(HexEntry entry, string hex, int delay)
    {
        if (entry.Open is { } open) await ClickTool(open, delay);
        await ClickTool(entry.Box, delay);
        // Never type into another program.
        CheckWindow();
        if (!IsDrawing || IsPaused) return;

        _ignoreKeysUntil = Environment.TickCount64 + 1000;
        Input.SendKeyDown(KeyCode.VcLeftControl);
        Input.SendKeyDown(KeyCode.VcA);
        await NOP(400_000);
        Input.SendKeyUp(KeyCode.VcA);
        Input.SendKeyUp(KeyCode.VcLeftControl);
        await NOP(600_000);
        CheckWindow();
        if (!IsDrawing || IsPaused) return;
        Input.SendText(hex);
        await NOP(1_000_000);
        CheckWindow();
        if (!IsDrawing || IsPaused) return;
        Input.SendKeyDown(KeyCode.VcEnter);
        await NOP(400_000);
        Input.SendKeyUp(KeyCode.VcEnter);
        await NOP(600_000);

        if (entry.Close is { } close) await ClickTool(close, delay);
    }

    /// <summary>Takes as long as <see cref="ToolClickTime" /> says.</summary>
    private static async Task ClickTool(Vector2 position, int delay)
    {
        if (!IsDrawing || IsPaused) return;
        // Games often react to a button only after they saw the mouse move over it.
        Input.MoveTo((short)(position.X - 1), (short)position.Y);
        await NOP(200_000);
        Input.MoveTo((short)position.X, (short)position.Y);
        await NOP(400_000);
        if (!IsDrawing) return;
        Input.SendClickDown(Input.MouseTypes.MouseLeft);
        await NOP(400_000);
        Input.SendClickUp(Input.MouseTypes.MouseLeft);
        await NOP(delay * 10_000L);
    }

    /// <summary>Glides to the start of a stroke, then nudges the cursor so that the target app notices it.</summary>
    private static async Task ApproachStroke(short x, short y)
    {
        const int steps = DrawPlan.GlideSteps;
        var from = Input.mousePos;
        var target = new Vector2(x, y);

        // Only the game Koleative gets the human-like movement, and only when a level is set.
        if (Koleative && HumanMouse.On)
        {
            await HumanMouse.Transit(target);
        }
        else
        {
            for (var i = 1; i <= steps && IsDrawing && !IsPaused; i++)
            {
                var at = Vector2.Lerp(from, target, i / (float)steps);
                Input.MoveTo((short)at.X, (short)at.Y);
                await NOP(ClickDelay * 2500L / steps);
            }
        }

        for (var i = 0; i < DrawPlan.Nudges && IsDrawing && !IsPaused; i++)
        {
            Input.MoveTo((short)(x - 1), y);
            await NOP(ClickDelay * 500L);
            Input.MoveTo(x, y);
        }
    }
}
