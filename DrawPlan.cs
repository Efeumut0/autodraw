using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using SkiaSharp;

namespace Autodraw;

/// <summary>What has to be selected in the target app before a stroke. Positions that are null are not clicked.</summary>
public record DrawTool(string Hex, Vector2? Color, Vector2? Tool);

/// <summary>Everything that decides which strokes an image is turned into.</summary>
public record PlanOptions
{
    public const byte Dfs = 0, EdgeFollowing = 1, OutlinesFirst = 2;

    public byte Algorithm { get; init; }
    public bool NoRetrace { get; init; }

    /// <summary>Null draws the black pixels only, otherwise all pixels that have a colour of the palette.</summary>
    public IReadOnlyList<PaletteColor>? Palette { get; init; }

    public ColorOrder Order { get; init; }

    /// <summary>Set when the colours are typed. The positions of the palette are not used then.</summary>
    public HexEntry? Entry { get; init; }

    /// <summary>Draw again what is missing on the screen afterwards.</summary>
    public bool Repair { get; init; }

    public int BrushSize { get; init; } = 1;
    public int ToolDelay { get; init; } = AdvancedSettings.DefaultToolDelay;

    /// <summary>Both are set when large areas have to be filled with the paint bucket.</summary>
    public Vector2? Brush { get; init; }
    public Vector2? Bucket { get; init; }
    public int FillArea { get; init; } = AdvancedSettings.DefaultFillArea;

    /// <summary>The longest distance between two points, for games that connect them. With 1, every pixel is visited.</summary>
    public int Spacing { get; init; } = 1;

    /// <summary>The same way of drawing, but only with the brush.</summary>
    public PlanOptions WithoutBucket()
    {
        return this with { Bucket = null, Repair = false };
    }
}

/// <summary>The strokes of an image, in order, with the tool that each one needs.</summary>
public class DrawPlan
{
    public List<List<PathPoint>> Strokes { get; } = new();
    public List<DrawTool?> Tools { get; } = new();
    public int ToolDelay { get; private init; }
    public HexEntry? Entry { get; private init; }

    /// <summary>Distance between neighbouring lines in pixels.</summary>
    public int Step { get; private init; }

    public static DrawPlan Create(SKBitmap image, PlanOptions options, Func<bool>? cancelled = null)
    {
        var clock = Stopwatch.StartNew();
        // Neighbouring lines of a round brush must overlap, otherwise gaps stay open between them.
        var step = Math.Max(1, (int)(options.BrushSize * 0.7));
        var plan = new DrawPlan { ToolDelay = options.ToolDelay, Entry = options.Entry, Step = step };
        var masks = options.Palette is null
            ? new List<PixelMask> { PixelMask.FromBlack(image, step) }
            : PixelMask.FromPalette(image, options.Palette, step);

        var order = Enumerable.Range(0, masks.Count).Where(i => masks[i].Count > 0);
        order = options.Order switch
        {
            ColorOrder.LightToDark when options.Palette is { } palette => order.OrderByDescending(i =>
                ImageProcessing.ToLab(AdvancedSettings.ParseHex(palette[i].Hex).GetValueOrDefault()).L),
            ColorOrder.AsListed => order,
            // Large areas first, so that small details end up on top.
            _ => order.OrderByDescending(i => masks[i].Count)
        };
        var layers = new List<Layer>();
        foreach (var i in order)
        {
            var color = options.Palette?[i];
            layers.Add(new Layer(masks[i], options, color?.Hex ?? "", options.Entry is null ? color?.Position?.ToVector() : null, cancelled));
        }

        if (options.Algorithm == PlanOptions.OutlinesFirst)
            foreach (var layer in layers)
                plan.Add(layer.Outlines, layer.BrushTool);

        foreach (var layer in layers)
        {
            plan.Add(layer.Rest, layer.BrushTool);
            plan.Add(layer.Fills, layer.BucketTool);
        }

        if (options.Spacing > step)
            for (var i = 0; i < plan.Strokes.Count; i++) plan.Strokes[i] = PathPlanner.Thin(plan.Strokes[i], options.Spacing, step);
        plan.PlanningTime = clock.Elapsed.TotalMilliseconds;
        return plan;
    }

    private void Add(List<List<PathPoint>> strokes, DrawTool? tool)
    {
        foreach (var stroke in strokes)
        {
            Strokes.Add(stroke);
            Tools.Add(tool);
        }
    }

    /// <summary>Mouse movements before the first pixel of a stroke: a glide, and then a few nudges.</summary>
    public const int GlideSteps = 100, Nudges = 10;

    /// <summary>Movements and waits, see <see cref="Drawing" />.</summary>
    private const int EventsPerToolClick = 4;

    /// <summary>Milliseconds that it took to make this plan.</summary>
    public double PlanningTime { get; private set; }

    private (int Waits, int Events, int Fills)[]? _work;

    /// <summary>What drawing one point needs: the waits after it, and the movements and clicks.</summary>
    public static (int Waits, int Events) WorkOf(PathPoint point)
    {
        // The button is released for a jump and pressed again.
        return point.Step == PathStep.Jump ? (2, 3) : (1, 1);
    }

    /// <summary>The same for all points of a stroke. Counted once, because it is needed many times.</summary>
    public (int Waits, int Events, int Fills) WorkOf(int stroke)
    {
        if (_work is null || _work.Length != Strokes.Count)
        {
            var work = new (int, int, int)[Strokes.Count];
            for (var i = 0; i < work.Length; i++)
            {
                int waits = 0, events = 0, fills = 0;
                foreach (var point in Strokes[i])
                {
                    var (pointWaits, pointEvents) = WorkOf(point);
                    waits += pointWaits;
                    events += pointEvents;
                    if (point.Step == PathStep.Fill) fills++;
                }

                work[i] = (waits, events, fills);
            }

            _work = work;
        }

        return _work[stroke];
    }

    /// <summary>
    ///     Milliseconds that are still left before each stroke. The last entry is zero, the first one is the total.
    /// </summary>
    public double[] RemainingTime(DrawSpeed speed)
    {
        var left = new double[Strokes.Count + 1];
        for (var i = Strokes.Count - 1; i >= 0; i--)
        {
            var (waits, events, fills) = WorkOf(i);
            // The button is pressed at the start and released at the end.
            events += GlideSteps + Nudges * 2 + 2;
            var time = waits * speed.Interval / 10_000d + fills * Drawing.FillHold + speed.ClickDelay * 0.75 + events * speed.EventCost +
                       ToolTime(i > 0 ? Tools[i - 1] : null, Tools[i], speed.EventCost);
            if (speed.HumanLevel > 0)
            {
                // The way to the stroke takes longer the further it is, instead of a quarter of the click delay.
                var from = i > 0 ? Strokes[i - 1][^1] : Strokes[i][0];
                var distance = new Vector2(Strokes[i][0].X - from.X, Strokes[i][0].Y - from.Y).Length();
                time += HumanMouse.AverageTransitTime(distance, speed.HumanLevel) - speed.ClickDelay * 0.25;
            }

            left[i] = left[i + 1] + Math.Max(time, speed.ShortestLine) + speed.ClickDelay * 0.25;
        }

        return left;
    }

    /// <summary>True if the colour has to be typed for this tool.</summary>
    public bool TypesColor(DrawTool? from, DrawTool? to)
    {
        return Entry is not null && to is not null && to.Hex != from?.Hex;
    }

    private double ToolTime(DrawTool? from, DrawTool? to, double eventCost)
    {
        var clicks = ToolClicks(from, to);
        var typing = 0;
        if (TypesColor(from, to))
        {
            clicks += 1 + (Entry!.Open is null ? 0 : 1) + (Entry.Close is null ? 0 : 1);
            typing = Drawing.TypeTime;
        }

        return clicks * (Drawing.ToolClickTime(ToolDelay) + EventsPerToolClick * eventCost) + typing;
    }

    /// <summary>The clicks that are needed to change from one tool to the next one.</summary>
    public static int ToolClicks(DrawTool? from, DrawTool? to)
    {
        if (to is null || to == from) return 0;
        var changesTool = to.Tool is not null && to.Tool != from?.Tool;
        return (changesTool ? 1 : 0) + (to.Color is not null ? 1 : 0);
    }

    private class Layer
    {
        public readonly DrawTool? BrushTool, BucketTool;
        public readonly List<List<PathPoint>> Outlines = new(), Rest, Fills = new();

        public Layer(PixelMask mask, PlanOptions options, string hex, Vector2? color, Func<bool>? cancelled)
        {
            var useBucket = options.Bucket is not null && options.Brush is not null;
            if (options.Palette is not null || options.Brush is not null) BrushTool = new DrawTool(hex, color, options.Brush);
            if (useBucket) BucketTool = new DrawTool(hex, color, options.Bucket);

            List<List<PathPoint>> Strokes(PixelMask part)
            {
                return PathPlanner.Plan(part, options.Algorithm == PlanOptions.EdgeFollowing, options.NoRetrace, cancelled);
            }

            var outlinesFirst = options.Algorithm == PlanOptions.OutlinesFirst;
            var rest = mask;
            if (outlinesFirst || useBucket)
            {
                var (border, inside) = mask.SplitBorder();
                if (useBucket)
                    foreach (var area in inside.TakeLargeAreas(options.FillArea))
                        Fills.Add(new List<PathPoint> { area });

                if (outlinesFirst) Outlines = Strokes(border);
                rest = outlinesFirst ? inside : border.Add(inside);
            }

            Rest = Strokes(rest);
        }
    }
}

/// <summary>The pixels that are drawn with one tool. With a thick brush, one cell stands for several pixels.</summary>
public class PixelMask
{
    public readonly bool[] Cells;
    public readonly int Width, Height;

    /// <summary>Size of a cell in pixels.</summary>
    public readonly int Step;

    public PixelMask(int width, int height, int step)
    {
        Width = width;
        Height = height;
        Step = step;
        Cells = new bool[width * height];
    }

    public int Count => Cells.Count(cell => cell);

    private static PixelMask ForImage(SKBitmap image, int step)
    {
        return new PixelMask((image.Width + step - 1) / step, (image.Height + step - 1) / step, step);
    }

    public static PixelMask FromBlack(SKBitmap image, int step)
    {
        var mask = ForImage(image, step);
        var pixels = image.GetPixelSpan();
        var counts = new int[mask.Cells.Length];
        for (var y = 0; y < image.Height; y++)
        for (var x = 0; x < image.Width; x++)
            if (pixels[y * image.RowBytes + x * image.BytesPerPixel] < 127)
                counts[y / step * mask.Width + x / step]++;

        // A line of one pixel must not disappear, although it covers only a small part of a cell.
        for (var i = 0; i < counts.Length; i++) mask.Cells[i] = counts[i] > 0 && counts[i] >= step * 0.8;
        return mask;
    }

    /// <summary>One mask for each colour. Every cell belongs to the colour that covers most of it.</summary>
    public static List<PixelMask> FromPalette(SKBitmap image, IReadOnlyList<PaletteColor> palette, int step)
    {
        var masks = palette.Select(_ => ForImage(image, step)).ToList();
        if (masks.Count == 0) return masks;

        var index = new Dictionary<uint, int>();
        for (var i = 0; i < palette.Count; i++)
            if (AdvancedSettings.ParseHex(palette[i].Hex) is { } color)
                index.TryAdd(0xFF000000 | color, i);

        var pixels = MemoryMarshal.Cast<byte, uint>(image.GetPixelSpan());
        var rowLength = image.RowBytes / 4;
        var counts = new int[palette.Count + 1];
        for (var cellY = 0; cellY < masks[0].Height; cellY++)
        for (var cellX = 0; cellX < masks[0].Width; cellX++)
        {
            Array.Clear(counts);
            for (var y = cellY * step; y < Math.Min(image.Height, (cellY + 1) * step); y++)
            for (var x = cellX * step; x < Math.Min(image.Width, (cellX + 1) * step); x++)
                counts[index.GetValueOrDefault(pixels[y * rowLength + x], palette.Count)]++;

            var best = 0;
            for (var i = 1; i < counts.Length; i++)
                if (counts[i] > counts[best]) best = i;
            if (best < palette.Count) masks[best].Cells[cellY * masks[0].Width + cellX] = true;
        }

        return masks;
    }

    /// <summary>Separates the cells that touch the outside, also diagonally, from the cells that are enclosed by them.</summary>
    public (PixelMask Border, PixelMask Inside) SplitBorder()
    {
        var border = new PixelMask(Width, Height, Step);
        var inside = new PixelMask(Width, Height, Step);
        for (var y = 0; y < Height; y++)
        for (var x = 0; x < Width; x++)
        {
            if (!Cells[y * Width + x]) continue;
            var enclosed = x > 0 && y > 0 && x < Width - 1 && y < Height - 1;
            for (var dy = -1; dy <= 1 && enclosed; dy++)
            for (var dx = -1; dx <= 1 && enclosed; dx++)
                enclosed = Cells[(y + dy) * Width + x + dx];
            (enclosed ? inside : border).Cells[y * Width + x] = true;
        }

        return (border, inside);
    }

    public PixelMask Add(PixelMask other)
    {
        for (var i = 0; i < Cells.Length; i++) Cells[i] |= other.Cells[i];
        return this;
    }

    /// <summary>
    ///     Removes every connected area with at least this many pixels, and returns the point of each one that is the
    ///     farthest from its edge.
    /// </summary>
    public List<PathPoint> TakeLargeAreas(int minimumPixels)
    {
        var points = new List<PathPoint>();
        var seen = new bool[Cells.Length];
        var depth = new int[Cells.Length];
        for (var start = 0; start < Cells.Length; start++)
        {
            if (!Cells[start] || seen[start]) continue;
            var area = new List<int> { start };
            seen[start] = true;
            for (var i = 0; i < area.Count; i++)
                foreach (var next in Neighbours(area[i]))
                    if (Cells[next] && !seen[next])
                    {
                        seen[next] = true;
                        area.Add(next);
                    }

            if ((long)area.Count * Step * Step < minimumPixels) continue;

            // Walk inwards from the edge. The cell that is reached last is the deepest one.
            var queue = new Queue<int>();
            foreach (var cell in area)
                if (Neighbours(cell).Count(next => Cells[next]) < 4)
                {
                    depth[cell] = 1;
                    queue.Enqueue(cell);
                }

            var deepest = start;
            while (queue.TryDequeue(out var cell))
            {
                deepest = cell;
                foreach (var next in Neighbours(cell))
                    if (Cells[next] && depth[next] == 0)
                    {
                        depth[next] = depth[cell] + 1;
                        queue.Enqueue(next);
                    }
            }

            // The brush covers the edge of a narrow area, so the bucket could hit the outline there.
            if (depth[deepest] < 3) continue;
            foreach (var cell in area) Cells[cell] = false;
            points.Add(ToPoint(deepest, PathStep.Fill));
        }

        return points;
    }

    private IEnumerable<int> Neighbours(int cell)
    {
        var x = cell % Width;
        if (x > 0) yield return cell - 1;
        if (x < Width - 1) yield return cell + 1;
        if (cell >= Width) yield return cell - Width;
        if (cell < Cells.Length - Width) yield return cell + Width;
    }

    public PathPoint ToPoint(int cell, PathStep step)
    {
        return new PathPoint(cell % Width * Step + Step / 2, cell / Width * Step + Step / 2, step);
    }
}
