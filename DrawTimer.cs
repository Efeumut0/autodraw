using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Threading;

namespace Autodraw;

/// <summary>Everything besides the plan that decides how long a drawing takes.</summary>
/// <param name="Interval">Wait after each pixel, in units of 100 nanoseconds.</param>
/// <param name="ClickDelay">Wait around each stroke, in milliseconds.</param>
/// <param name="ShortestLine">Milliseconds that every stroke takes at least.</param>
/// <param name="EventCost">Milliseconds that Windows needs for one movement or click, on top of the waits.</param>
/// <param name="HumanLevel">The level of <see cref="HumanMouse" />, or 0 while it is not used.</param>
public readonly record struct DrawSpeed(int Interval, int ClickDelay, int ShortestLine, double EventCost, int HumanLevel = 0)
{
    /// <summary>The current settings.</summary>
    public static DrawSpeed Current => new(Drawing.Interval, Drawing.ClickDelay, Drawing.Mode?.ShortestLine ?? 0, DrawTimer.EventCost,
        Drawing.Koleative ? HumanMouse.Level : 0);
}

/// <summary>
///     Knows how long the rest of a drawing takes. It measures what the mouse events really cost on this computer, and
///     counts down with the clock instead of the pixels, so that a second on the screen is a second.
/// </summary>
public class DrawTimer
{
    /// <summary>Milliseconds for one mouse event before anything was measured.</summary>
    private const double UsualCost = 0.15;

    // The cost from before counts as much as this many events. A guess is given up much faster.
    private const double KnownWeight = 300, GuessWeight = 40;

    // What happened longer ago than this many milliseconds hardly matters. Another program can slow the mouse down.
    private const double Memory = 15_000;

    private static double[]? _savedCosts;

    private readonly DrawPlan _plan;
    private readonly DrawSpeed _speed;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private double _cost, _extra, _events;
    private double[] _left;
    private double _leftCost, _paused, _lastNow, _end;
    private double _lastWaited = Drawing.Waited;
    private long _lastEvents = Input.Events;
    private bool _started;
    private readonly bool _measuredBefore = Config.GetEntry("eventCost" + Backend) is not null;

    public DrawTimer(DrawPlan plan, DrawSpeed speed)
    {
        _plan = plan;
        _speed = speed;
        _cost = _leftCost = speed.EventCost;
        _events = _measuredBefore ? KnownWeight : GuessWeight;
        _extra = _cost * _events;
        _left = plan.RemainingTime(speed);
    }

    // The two ways of moving the mouse are not equally fast.
    private static int Backend => Input.forceUio ? 1 : 0;

    /// <summary>What one mouse event cost in the last drawing, in milliseconds.</summary>
    public static double EventCost => (_savedCosts ??= new[] { LoadCost(0), LoadCost(1) })[Backend];

    private static double LoadCost(int backend)
    {
        return double.TryParse(Config.GetEntry("eventCost" + backend), NumberStyles.Float, CultureInfo.InvariantCulture, out var cost) && cost is >= 0 and < 50
            ? cost
            : UsualCost;
    }

    /// <summary>Milliseconds since the start without the pauses.</summary>
    private double Now => _clock.Elapsed.TotalMilliseconds - _paused;

    /// <summary>Milliseconds until the drawing is finished. Can be read from any thread.</summary>
    public double Left => Math.Max(1, Volatile.Read(ref _end) - _clock.Elapsed.TotalMilliseconds);

    /// <summary>Compares the clock with what is left to do.</summary>
    /// <param name="stroke">The stroke that is being drawn.</param>
    /// <param name="waits">Waits of this stroke that are left.</param>
    /// <param name="events">Mouse events of this stroke that are left.</param>
    /// <param name="spent">Milliseconds since this stroke began, or null if it only starts now.</param>
    public void Update(int stroke, int waits, int events, double? spent)
    {
        var now = Now;
        var passed = now - _lastNow;
        Measure(passed);
        _lastNow = now;

        if (Math.Abs(_cost - _leftCost) > _leftCost * 0.01 + 0.0005)
        {
            _leftCost = _cost;
            _left = _plan.RemainingTime(_speed with { EventCost = _cost });
        }

        var left = _left[stroke];
        if (spent is { } gone)
            left = _left[stroke + 1] + _speed.ClickDelay * 0.25 +
                   Math.Max(waits * _speed.Interval / 10_000d + events * _cost, _speed.ShortestLine - gone);

        var target = now + _paused + left;
        var difference = target - _end;
        // Small corrections are spread out, so that no second is skipped or shown for long.
        if (_started && (_measuredBefore || now > 1000) && Math.Abs(difference) < left * 0.1 + 1000)
            target = _end + Math.Clamp(difference, passed * -0.05, passed * 0.05);
        _started = true;
        Volatile.Write(ref _end, target);
    }

    private void Measure(double passed)
    {
        double waited = Drawing.Waited;
        var events = Input.Events;
        var keep = Math.Exp(-passed / Memory);
        _extra = _extra * keep + Math.Max(0, passed - (waited - _lastWaited));
        _events = _events * keep + (events - _lastEvents);
        _lastWaited = waited;
        _lastEvents = events;
        if (_events > 1) _cost = _extra / _events;
    }

    /// <summary>Leaves out the time in which nothing was drawn.</summary>
    /// <param name="milliseconds">How long the pause was.</param>
    public void Skip(double milliseconds)
    {
        _paused += milliseconds;
        Volatile.Write(ref _end, _end + milliseconds);
    }

    /// <summary>Remembers the cost of the mouse events for the next estimate.</summary>
    public void Save()
    {
        // Too short to say anything.
        if (Now < 1000) return;
        _ = EventCost;
        _savedCosts![Backend] = Math.Clamp(_cost, 0, 49);
        Config.SetEntry("eventCost" + Backend, _savedCosts[Backend].ToString("0.0000", CultureInfo.InvariantCulture));
    }

    /// <summary>Milliseconds for everything from the start key until the last pixel.</summary>
    public static double Total(DrawPlan plan, DrawSpeed speed, IEnumerable<InputAction> actions, bool repair)
    {
        // The image is planned again when the drawing starts, and the window below gets the focus.
        var time = plan.PlanningTime + 60 + plan.RemainingTime(speed)[0];
        // Looking for missed parts. How many there are is only known then.
        if (repair) time += 500;

        Vector2? from = null;
        foreach (var action in actions)
        {
            time += action.Delay;
            if (action.Position is not { } position) continue;
            if (action.Speed > 0 && from is { } start) time += Vector2.Distance(start, position) / action.Speed * 1000;
            from = position;
        }

        return time;
    }
}
