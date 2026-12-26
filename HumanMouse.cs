using System;
using System.Numerics;
using System.Threading.Tasks;

namespace Autodraw;

/// <summary>
///     Moves the mouse the way a hand would, so that a watcher cannot tell it apart from a person. It bends transit
///     moves into an arc, speeds up in the middle and slows at the ends, adds a steady tremor, pauses now and then, and
///     sometimes shoots a little past the target and corrects. Only used for the game Koleative, see
///     <see cref="Autodraw.Koleative" />. The amount is set by <see cref="Level" />.
/// </summary>
public static class HumanMouse
{
    /// <summary>0 is off (the mouse moves as usual), 100 is the most human-like. The user sets it. Saved with the settings.</summary>
    public static int Level;

    /// <summary>True while a level is set. Koleative is checked by the caller.</summary>
    public static bool On => Level > 0;

    private static readonly Random Rng = new();

    // A tremor that keeps running across points and strokes, so it never resets into a regular pattern. Physiological
    // hand tremor sits around 8-12 Hz with a slower drift under it.
    private static double _phase;
    private const float FastHz = 10f, SlowHz = 1.6f;

    // The last direction the mouse went, used to place the tremor while it stands still.
    private static Vector2 _lastDir = new(1, 0);

    /// <summary>0 at both numbers, 1 in the middle. Scales the user's level into the real amounts.</summary>
    private static float K => Math.Clamp(Level, 0, 100) / 100f;

    /// <summary>
    ///     Draws from where the mouse is to <paramref name="target" />, pen down, over about the same time the plain
    ///     move would take. Adds a small tremor the whole way and, now and then, a short pause. The tremor is bounded,
    ///     so the line never drifts away from its path.
    /// </summary>
    public static async Task DrawTo(Vector2 target, long budgetTicks)
    {
        var from = Input.mousePos;
        var dir = target - from;
        var dist = dir.Length();
        if (dist > 0.01f) _lastDir = dir / dist;

        var budgetMs = Math.Max(0, budgetTicks / 10_000d);
        // One sent position every ~11-17 ms, like a real pointer, but at least one and never a long burst.
        var sampleMs = 11 + Rng.NextDouble() * 6;
        var steps = (int)Math.Clamp(Math.Round(budgetMs / sampleMs), 1, 6);

        var amp = 0.3f + 1.8f * K; // Perpendicular tremor in pixels.
        var perp = new Vector2(-_lastDir.Y, _lastDir.X);

        for (var i = 1; i <= steps && Drawing.IsDrawing && !Drawing.IsPaused; i++)
        {
            var t = i / (float)steps;
            var at = Vector2.Lerp(from, target, t) + perp * (Tremor(0) * amp) + _lastDir * (Tremor(19) * amp * 0.4f);
            MoveClamped(at);
            Advance(sampleMs);

            var wait = budgetMs / steps * (1 + (Rng.NextDouble() * 2 - 1) * 0.4 * K);
            await Drawing.NOP((long)(wait * 10_000));

            // A hand stalls for a blink every so often. More often at a higher level.
            if (i < steps && Rng.NextDouble() < 0.015 * K)
                await Drawing.NOP((long)((30 + Rng.NextDouble() * 110) * 10_000));
        }
    }

    /// <summary>Milliseconds that <see cref="Transit" /> takes on average, for the estimated time.</summary>
    public static double AverageTransitTime(float distance, int level)
    {
        var k = Math.Clamp(level, 0, 100) / 100d;
        return distance < 1.5f ? 0 : TransitTime(distance, k) + 0.25 * k * 85;
    }

    private static double TransitTime(float distance, double k)
    {
        return Math.Clamp(70 + 0.55 * distance * (1 + 0.5 * k), 90, 1100);
    }

    /// <summary>
    ///     Moves from where the mouse is to <paramref name="target" />, pen up, along a bowed path with a bell-shaped
    ///     speed (fast in the middle, slow at the ends) and a tremor that fades out at the target. Sometimes it shoots a
    ///     little past and settles back. Used to reach the start of a stroke.
    /// </summary>
    public static async Task Transit(Vector2 target)
    {
        var from = Input.mousePos;
        var dir = target - from;
        var dist = dir.Length();
        if (dist < 1.5f)
        {
            MoveClamped(target);
            return;
        }

        _lastDir = dir / dist;
        var perp = new Vector2(-_lastDir.Y, _lastDir.X);

        // Overshoot a little, now and then, and correct. Keeps the aim from being suspiciously exact.
        var overshoot = Vector2.Zero;
        if (Rng.NextDouble() < 0.25 * K) overshoot = _lastDir * (float)(3 + 10 * K * Rng.NextDouble());

        var durationMs = TransitTime(dist, K);
        var sampleMs = 11 + Rng.NextDouble() * 6;
        var steps = (int)Math.Clamp(Math.Round(durationMs / sampleMs), 2, 400);

        var bow = (float)(dist * (0.03 + 0.07 * K) * (Rng.NextDouble() < 0.5 ? 1 : -1));
        if (bow > 60) bow = 60;
        if (bow < -60) bow = -60;
        var tremorAmp = 0.5f + 2.5f * K;
        var aim = target + overshoot;

        for (var i = 1; i <= steps && Drawing.IsDrawing && !Drawing.IsPaused; i++)
        {
            var t = i / (float)steps;
            var ease = Ease(t); // 0..1, slow-fast-slow.
            var fade = 1 - t; // Tremor vanishes as it arrives.
            var at = Vector2.Lerp(from, aim, ease)
                     + perp * (bow * MathF.Sin(MathF.PI * ease))
                     + perp * (Tremor(0) * tremorAmp * fade)
                     + _lastDir * (Tremor(19) * tremorAmp * 0.4f * fade);
            MoveClamped(at);
            Advance(sampleMs);
            await Drawing.NOP((long)(durationMs / steps * 10_000));
        }

        // Settle onto the real target after an overshoot.
        if (overshoot != Vector2.Zero && Drawing.IsDrawing && !Drawing.IsPaused)
        {
            var settleMs = 60 + Rng.NextDouble() * 50;
            var settleSteps = (int)Math.Clamp(Math.Round(settleMs / sampleMs), 2, 20);
            var start = Input.mousePos;
            for (var i = 1; i <= settleSteps && Drawing.IsDrawing && !Drawing.IsPaused; i++)
            {
                MoveClamped(Vector2.Lerp(start, target, Ease(i / (float)settleSteps)));
                Advance(sampleMs);
                await Drawing.NOP((long)(settleMs / settleSteps * 10_000));
            }
        }
    }

    // Smooth-fast-slow easing (min-jerk). 0 at t=0, 1 at t=1.
    private static float Ease(float t)
    {
        return t * t * t * (t * (t * 6 - 15) + 10);
    }

    // Two octaves of smooth noise over the running phase, in about -1..1.
    private static float Tremor(int seed)
    {
        return Noise((float)_phase * FastHz + seed) * 0.6f + Noise((float)_phase * SlowHz + seed + 101) * 0.4f;
    }

    private static void Advance(double sampleMs)
    {
        _phase += sampleMs / 1000d;
    }

    private static void MoveClamped(Vector2 at)
    {
        var x = (short)Math.Clamp(MathF.Round(at.X), 0, 32000);
        var y = (short)Math.Clamp(MathF.Round(at.Y), 0, 32000);
        Input.MoveTo(x, y);
    }

    private static float Noise(float x)
    {
        var left = (int)MathF.Floor(x);
        var f = x - left;
        var u = f * f * (3 - 2 * f);
        return float.Lerp(Corner(left), Corner(left + 1), u);
    }

    private static float Corner(int x)
    {
        unchecked
        {
            var hash = (uint)(x * 374761393 + 668265263);
            hash = (hash ^ (hash >> 13)) * 1103515245;
            hash ^= hash >> 16;
            return (hash & 0xFFFF) / 32767.5f - 1;
        }
    }
}
