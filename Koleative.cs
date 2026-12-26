using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;

namespace Autodraw;

/// <summary>What AutoDraw knows about the drawing game Koleative.</summary>
public static class Koleative
{
    /// <summary>The colours in the brush panel of the game, in its order.</summary>
    public static readonly string[] Colors =
    {
        "1E1B18", "F8FAFC", "DC2626", "EA580C", "EAB308", "16A34A", "0D9488", "2563EB", "9333EA", "EC4899"
    };

    private const int Red = 2, Tolerance = 10, SmallestSize = 8, LargestSize = 120;

    private readonly record struct Square(Vector2 Center, float Size);

    /// <summary>Looks for the brush panel on all screens. Colours that are not visible are missing in the result.</summary>
    public static async Task<Dictionary<string, Vector2>> FindOnScreen(Screens screens)
    {
        var area = new PixelRect();
        foreach (var screen in screens.All) area = area.Width == 0 ? screen.Bounds : area.Union(screen.Bounds);
        if (area.Width == 0) return new Dictionary<string, Vector2>();

        return await Task.Run(() =>
        {
            var pixels = Native.Capture(area.X, area.Y, area.Width, area.Height);
            if (pixels is null) return new Dictionary<string, Vector2>();
            return Find(pixels, area.Width, area.Height)
                .ToDictionary(found => found.Key, found => found.Value + new Vector2(area.X, area.Y));
        });
    }

    /// <summary>
    ///     Reads the places of the colours again, because the panel moves with the browser window and its zoom. Returns
    ///     null if a colour that is needed is not visible. Then nothing may be drawn, the clicks would hit the canvas.
    /// </summary>
    public static async Task<PlanOptions?> Refresh(PlanOptions options, Screens screens)
    {
        if (!Drawing.Koleative || options.Entry is not null || options.Palette is not { } palette) return options;
        if (!palette.Any(color => Colors.Contains(color.Hex))) return options;

        // Windows needs a moment to show what was behind the preview.
        await Task.Delay(150);
        var places = await FindOnScreen(screens);
        var fresh = new List<PaletteColor>();
        foreach (var old in palette)
        {
            var color = old.Copy();
            if (places.TryGetValue(color.Hex, out var place)) color.Position = ScreenPoint.From(place);
            else if (Colors.Contains(color.Hex) && color.Position is not null) return null;
            fresh.Add(color);
        }

        return options with { Palette = fresh };
    }

    /// <summary>Finds the squares of the palette in a picture of the screen.</summary>
    public static Dictionary<string, Vector2> Find(uint[] pixels, int width, int height)
    {
        var squares = FindSquares(pixels, width, height);
        var best = new Dictionary<string, Vector2>();
        foreach (var anchor in squares[Red])
        {
            // Lines on the canvas have the same colours. Only the panel has all of them in the same size next to each other.
            var found = new Dictionary<string, Vector2>();
            for (var i = 0; i < Colors.Length; i++)
            {
                var near = squares[i]
                    .Where(square => Math.Abs(square.Size - anchor.Size) <= anchor.Size * 0.3f &&
                                     Vector2.Distance(square.Center, anchor.Center) <= anchor.Size * 10)
                    .OrderBy(square => Vector2.Distance(square.Center, anchor.Center)).ToList();
                if (near.Count > 0) found[Colors[i]] = near[0].Center;
            }

            if (found.Count > best.Count) best = found;
        }

        // Fewer than that is not the panel.
        return best.Count >= 6 ? best : new Dictionary<string, Vector2>();
    }

    private static List<Square>[] FindSquares(uint[] pixels, int width, int height)
    {
        var wanted = Colors.Select(hex => AdvancedSettings.ParseHex(hex).GetValueOrDefault()).ToArray();
        var squares = wanted.Select(_ => new List<Square>()).ToArray();
        var seen = new bool[pixels.Length];
        var open = new Stack<int>();
        const int step = SmallestSize / 2;

        for (var y = 0; y < height; y += step)
        for (var x = 0; x < width; x += step)
        {
            var start = y * width + x;
            if (seen[start]) continue;
            var index = Array.FindIndex(wanted, color => IsClose(pixels[start], color));
            if (index < 0) continue;

            int left = x, right = x, top = y, bottom = y, count = 0;
            seen[start] = true;
            open.Push(start);
            while (open.TryPop(out var cell))
            {
                count++;
                int cellX = cell % width, cellY = cell / width;
                (left, right) = (Math.Min(left, cellX), Math.Max(right, cellX));
                (top, bottom) = (Math.Min(top, cellY), Math.Max(bottom, cellY));
                if (cellX > 0) Visit(cell - 1);
                if (cellX < width - 1) Visit(cell + 1);
                if (cellY > 0) Visit(cell - width);
                if (cellY < height - 1) Visit(cell + width);
            }

            int wide = right - left + 1, high = bottom - top + 1;
            if (Math.Min(wide, high) < SmallestSize || Math.Max(wide, high) > LargestSize) continue;
            // The box for any other colour is wider, and lines do not fill their area.
            if (Math.Max(wide, high) > Math.Min(wide, high) * 1.25 || count < wide * high * 0.8) continue;
            squares[index].Add(new Square(new Vector2((left + right) / 2, (top + bottom) / 2), (wide + high) / 2f));

            void Visit(int cell)
            {
                if (seen[cell] || !IsClose(pixels[cell], wanted[index])) return;
                seen[cell] = true;
                open.Push(cell);
            }
        }

        return squares;
    }

    private static bool IsClose(uint a, uint b)
    {
        return Math.Abs((int)(a & 0xFF) - (int)(b & 0xFF)) <= Tolerance &&
               Math.Abs((int)((a >> 8) & 0xFF) - (int)((b >> 8) & 0xFF)) <= Tolerance &&
               Math.Abs((int)((a >> 16) & 0xFF) - (int)((b >> 16) & 0xFF)) <= Tolerance;
    }
}
