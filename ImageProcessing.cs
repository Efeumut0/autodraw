using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using SkiaSharp;

namespace Autodraw;

public static class ImageProcessing
{
    private static readonly Pattern patternCrosshatch = new()
    {
        Pat =
            "0 0 0 1 0 0 0\n0 0 0 1 0 0 0\n0 0 0 1 0 0 0\n1 1 1 1 1 1 1\n0 0 0 1 0 0 0\n0 0 0 1 0 0 0\n0 0 0 1 0 0 0\n",
        Width = 7, Height = 7
    };

    private static readonly Pattern patternDiagCross = new()
    {
        Pat =
            "1 0 0 0 0 0 1\n0 1 0 0 0 1 0\n0 0 1 0 1 0 0\n0 0 0 1 0 0 0\n0 0 1 0 1 0 0\n0 1 0 0 0 1 0\n1 0 0 0 0 0 1\n",
        Width = 6,
        Height = 6
    };

    private static readonly List<int[]> listCrosshatch = ReadPattern(patternCrosshatch.Pat);
    private static readonly List<int[]> listDiagCross = ReadPattern(patternDiagCross.Pat);

    public static Filters _currentFilters = new()
        { Invert = false, MaxThreshold = 127, AlphaThreshold = 200 };

    public static List<int[]> ReadPattern(string pat)
    {
        var lines = pat.Split('\n');

        List<int[]> positions = new();

        for (var i = 0; i < lines.Length; i++)
        {
            var numbers = lines[i].Split(' ');

            for (var j = 0; j < numbers.Length; j++)
                if (numbers[j] == "1")
                    positions.Add(new[] { j, i });
        }

        return positions;
    }
    
    // TODO: Rewrite allat to be image based patterns 🙄

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint MakePixel(byte red, byte green, byte blue, byte alpha)
    {
        return (uint)((alpha << 24) | (blue << 16) | (green << 8) | red);
    }

    private static unsafe void GetPixel(uint* input, out byte red, out byte green, out byte blue, out byte alpha)
    {
        red = (byte)(*input & 0xFF);
        green = (byte)((*input >> 8) & 0xFF);
        blue = (byte)((*input >> 16) & 0xFF);
        alpha = (byte)((*input >> 24) & 0xFF);
    }
    
    public static byte AdjustThresh(byte rByte, byte gByte, byte bByte, byte aByte,  bool doinvert, float maxthresh, float minthresh, byte athresh)
    {
        float lumen = (rByte + gByte + bByte) / 3;
        byte localThresh = (byte)(lumen > maxthresh || lumen < minthresh || aByte < athresh ? 255 : 0);
        localThresh = doinvert == false ? localThresh : (byte)(255 - localThresh);
        return localThresh;
    }
    
    private static byte GetThreshold(float luminosity, byte alphaByte, Filters filterSettings)
    {
        byte threshByte =
            (byte)(luminosity > filterSettings.MaxThreshold || luminosity < filterSettings.MinThreshold || alphaByte < filterSettings.AlphaThreshold
                ? 255
                : 0); // Thresholds Filter
        return filterSettings.Invert == false ? threshByte : (byte)(255 - threshByte); // Invert
    }

    private static unsafe byte GetOutlineAlpha(int y, int x, uint* basePtr, int width, int height, byte threshByte, Filters filterSettings)
    {
        byte returnByte = 255;
        var doOutline = false;
        foreach (var i in Enumerable.Range(0, 4))
        {
            uint* pixelAddress;
            var outOfBounds = i switch
            {
                0 => y - 1 < 0,
                1 => x - 1 < 0,
                2 => x + 1 >= width,
                3 => y + 1 >= height,
                _ => false
            };
            if (outOfBounds)
            {
                doOutline = true;
            }
            else
            {
                pixelAddress = i switch
                {
                    0 => basePtr + width * (y - 1) + x,
                    1 => basePtr + width * y + (x - 1),
                    2 => basePtr + width * y + (x + 1),
                    3 => basePtr + width * (y + 1) + x,
                    _ => throw new ArgumentException($"Invalid value {i}")
                };
                GetPixel(pixelAddress, out var rByte, out var gByte, out var bByte, out var aByte);
                byte localThresh = AdjustThresh(rByte, gByte, bByte, aByte, filterSettings.Invert, filterSettings.MaxThreshold, filterSettings.MinThreshold, filterSettings.AlphaThreshold);
                if (localThresh == 255) doOutline = true;
            }
        }
        if (doOutline) returnByte = 0;
        return returnByte;
    }

    private static byte GetPatternAlpha(int y, int x, byte returnByte, Filters filterSettings)
    {
        if (returnByte != 0 && (filterSettings.Crosshatch || filterSettings.DiagCrosshatch || filterSettings.HorizontalLines > 0 || filterSettings.VerticalLines > 0))
        {
            if (filterSettings.DiagCrosshatch) // Diag Crosshatch
                foreach (var patPoint in listDiagCross)
                    if (x % patternDiagCross.Width == patPoint[0] && y % patternDiagCross.Height == patPoint[1])
                        returnByte = 0;
            if (filterSettings.Crosshatch) // Crosshatch
                foreach (var patPoint in listCrosshatch)
                    if (x % patternCrosshatch.Width == patPoint[0] && y % patternCrosshatch.Height == patPoint[1])
                        returnByte = 0;
        }
        return returnByte;
    }

    private static bool IsAnyPatternSet(this Filters filters)
    {
        return filters.Crosshatch || filters.DiagCrosshatch;
    }

    private static unsafe SKBitmap GenerateBorder(int thickness, int width, int height)
    {
        // Could move this to SkiaSharp SKPaint stuff but nahhh.
        
        SKBitmap borderBitmap = new SKBitmap(width, height);
        
        var srcPtr = (byte*)borderBitmap.GetPixels().ToPointer();

        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            byte returnByte = 255;
            if (x < thickness || x >= width - thickness ||
                y < thickness || y >= height - thickness) returnByte = 0;
            
            *srcPtr++ = returnByte;
            *srcPtr++ = returnByte;
            *srcPtr++ = returnByte;
            *srcPtr++ = 255;
        }

        return borderBitmap;
    }

    private static unsafe SKBitmap GeneratePattern(int horizontal, int vertical, int width, int height)
    {
        SKBitmap patternBitmap = new SKBitmap(width, height);
        
        var srcPtr = (byte*)patternBitmap.GetPixels().ToPointer();

        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            byte returnByte = 255;
            if (horizontal > 0)
                if (y % horizontal == 0)
                    returnByte = 0;
            if (vertical > 0)
                if (x % vertical == 0)
                    returnByte = 0;
            
            *srcPtr++ = returnByte;
            *srcPtr++ = returnByte;
            *srcPtr++ = returnByte;
            *srcPtr++ = 255;
        }

        return patternBitmap;
    }
    
    public static SKBitmap Process(SKBitmap sourceBitmap, Filters filterSettings)
    {
        if (filterSettings.LineArt == 0 && !filterSettings.Dither) return ApplyFilters(sourceBitmap, filterSettings);

        // These replace the thresholds. The other filters are applied to their result.
        using var prepared = filterSettings.LineArt > 0
            ? ImageTools.LineArt(sourceBitmap, filterSettings.LineArt, filterSettings.AlphaThreshold)
            : ImageTools.Dither(sourceBitmap, filterSettings.AlphaThreshold);
        var rest = filterSettings.Copy();
        rest.MinThreshold = 0;
        rest.MaxThreshold = 127;
        rest.AlphaThreshold = 1;
        return ApplyFilters(prepared, rest);
    }

    private static unsafe SKBitmap ApplyFilters(SKBitmap sourceBitmap, Filters filterSettings)
    {
        var height = sourceBitmap.Height;
        var width = sourceBitmap.Width;
        
        SKBitmap outputBitmap = new(width, height);
        var basePtr = (uint*)sourceBitmap.GetPixels().ToPointer();
        var returnPtr = (uint*)outputBitmap.GetPixels().ToPointer();
        var isPatSet = filterSettings.IsAnyPatternSet();
        var outline = filterSettings.Outline;

        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var srcPtr = basePtr + width * y + x;
            GetPixel(srcPtr, out var redByte, out var greenByte, out var blueByte, out var alphaByte);
            var luminosity = (redByte + greenByte + blueByte) / 3;
            byte threshByte = GetThreshold(luminosity, alphaByte, filterSettings);
        
            if (threshByte == 255)
            {
                *returnPtr++ = 0xffffffff;
                continue;
            }
        
            byte returnByte = 255;
            if (outline)
            {
                returnByte = GetOutlineAlpha(y, x, basePtr, width, height, threshByte, filterSettings);
            }
        
            if (isPatSet)
            {
                returnByte = GetPatternAlpha(y, x, returnByte, filterSettings);
            }
            else if (!outline)
            {
                returnByte = threshByte;
            }
            *returnPtr++ = MakePixel(returnByte, returnByte, returnByte, 255);
        }
        
        if (filterSettings.ErosionAdvanced > 0)
            outputBitmap = Replace(outputBitmap, Dilate(outputBitmap, filterSettings.ErosionAdvanced));

        if (filterSettings.InlineAdvanced > 0 || filterSettings.InlineBorderAdvanced > 0 || filterSettings.OutlineAdvanced > 0 ||
            filterSettings.HorizontalLines > 0 || filterSettings.VerticalLines > 0 || filterSettings.BorderAdvanced > 0)
        {
            // Every enabled effect draws on its own layer, then the black parts of all layers are combined.
            SKBitmap merged = new(width, height);
            merged.Erase(SKColors.White);
            using (var canvas = new SKCanvas(merged))
            {
                var hasEffect = false;

                void Merge(SKBitmap layer)
                {
                    using SKPaint darken = new() { BlendMode = SKBlendMode.Darken };
                    canvas.DrawBitmap(layer, 0, 0, darken);
                    layer.Dispose();
                    hasEffect = true;
                }

                if (filterSettings.InlineAdvanced > 0)
                {
                    // The part of the shape that shrinking it removes.
                    using var shrunk = Dilate(outputBitmap, filterSettings.InlineAdvanced);
                    Merge(Lighten(Invert(shrunk), outputBitmap));
                }

                if (filterSettings.OutlineAdvanced > 0)
                {
                    // The part that growing the shape adds.
                    using var inverted = Invert(outputBitmap);
                    using var grown = Dilate(inverted, filterSettings.OutlineAdvanced);
                    Merge(Lighten(Invert(grown), inverted));
                }

                if (filterSettings.InlineBorderAdvanced > 0)
                    Merge(Lighten(GenerateBorder(filterSettings.InlineBorderAdvanced, width, height), outputBitmap));

                if (filterSettings.HorizontalLines > 0 || filterSettings.VerticalLines > 0)
                    Merge(Lighten(GeneratePattern(filterSettings.HorizontalLines, filterSettings.VerticalLines, width, height), outputBitmap));

                if (filterSettings.BorderAdvanced > 0)
                {
                    if (!hasEffect) canvas.DrawBitmap(outputBitmap, 0, 0);
                    Merge(GenerateBorder(filterSettings.BorderAdvanced, width, height));
                }
            }

            outputBitmap = Replace(outputBitmap, merged);
        }

        return outputBitmap;
    }

    private static SKBitmap Replace(SKBitmap old, SKBitmap replacement)
    {
        old.Dispose();
        return replacement;
    }

    private static SKBitmap Redraw(SKBitmap source, SKPaint paint)
    {
        SKBitmap result = new(source.Width, source.Height);
        result.Erase(SKColors.White);
        using var canvas = new SKCanvas(result);
        canvas.DrawBitmap(source, 0, 0, paint);
        return result;
    }

    /// <summary>Grows the white parts by the given number of pixels.</summary>
    private static SKBitmap Dilate(SKBitmap source, int radius)
    {
        using var filter = SKImageFilter.CreateDilate(radius, radius);
        using SKPaint paint = new() { ImageFilter = filter };
        return Redraw(source, paint);
    }

    private static SKBitmap Invert(SKBitmap source)
    {
        using var filter = SKColorFilter.CreateColorMatrix(new[]
        {
            -1f, 0f, 0f, 0f, 1f,
            0f, -1f, 0f, 0f, 1f,
            0f, 0f, -1f, 0f, 1f,
            0f, 0f, 0f, 1f, 0f
        });
        using SKPaint paint = new() { ColorFilter = filter };
        return Redraw(source, paint);
    }

    /// <summary>Keeps only the pixels that are black in both images. Draws on, and returns, the first one.</summary>
    private static SKBitmap Lighten(SKBitmap target, SKBitmap other)
    {
        using var canvas = new SKCanvas(target);
        using SKPaint paint = new() { BlendMode = SKBlendMode.Lighten };
        canvas.DrawBitmap(other, 0, 0, paint);
        return target;
    }

    public static bool HasSomethingToDraw(SKBitmap processed, bool colors = false)
    {
        var pixels = processed.GetPixelSpan();
        // Colours that are not drawn are transparent, in black and white images they are white.
        for (var i = 0; i < pixels.Length; i += 4)
            if (colors ? pixels[i + 3] > 0 : pixels[i] < 127) return true;
        return false;
    }

    /// <summary>Replaces every pixel with the closest colour of the palette. Skipped pixels become transparent.</summary>
    /// <param name="background">Pixels that are closest to this colour are skipped. Null skips no colour.</param>
    public static SKBitmap ProcessColors(SKBitmap source, IReadOnlyList<PaletteColor> palette, uint? background, byte alphaThreshold)
    {
        // Zero stands for the background and for colours that the user skips.
        var colors = palette.Select(color => (Color: 0xFF000000 | AdvancedSettings.ParseHex(color.Hex).GetValueOrDefault(), color.Skip))
            .Select(color => (Result: color.Skip ? 0 : color.Color, Lab: ToLab(color.Color))).ToList();
        if (background is { } skip) colors.Insert(0, (0, ToLab(skip)));

        // For every pixel the closest colour as an index, -1 for transparent pixels.
        var closest = new int[source.Width * source.Height];
        var labs = new (float L, float A, float B)[closest.Length];
        var isMixed = new bool[closest.Length];
        var known = new Dictionary<uint, (int Index, (float, float, float) Lab, bool Mixed)>();
        var result = new SKBitmap(source.Width, source.Height);
        var from = EditLayer.Pixels(source);
        var to = EditLayer.Pixels(result);
        for (var i = 0; i < from.Length; i++)
        {
            var alpha = from[i] >> 24;
            if (alpha < Math.Max(1u, alphaThreshold))
            {
                closest[i] = -1;
                continue;
            }

            // What the pixel looks like on a white page.
            var missing = 255 - alpha;
            var red = Math.Min(255, ((from[i] >> 16) & 0xFF) + missing);
            var green = Math.Min(255, ((from[i] >> 8) & 0xFF) + missing);
            var blue = Math.Min(255, (from[i] & 0xFF) + missing);
            var color = (red << 16) | (green << 8) | blue;
            if (!known.TryGetValue(color, out var match))
            {
                var lab = ToLab(color);
                var best = Enumerable.Range(0, colors.Count).MinBy(index => Distance(lab, colors[index].Lab));
                known[color] = match = (best, lab, Distance(lab, colors[best].Lab) > MixedDistance);
            }

            (closest[i], labs[i], isMixed[i]) = match;
        }

        // Soft edges are a mix of the colours on both sides, which can look like a third one. Red on white would get
        // a yellow border for example. Such pixels take the colour of a neighbour.
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
        {
            var i = y * source.Width + x;
            var best = closest[i];
            if (best < 0) continue;
            if (isMixed[i])
            {
                var distance = float.MaxValue;
                for (var ny = Math.Max(0, y - 1); ny <= Math.Min(source.Height - 1, y + 1); ny++)
                for (var nx = Math.Max(0, x - 1); nx <= Math.Min(source.Width - 1, x + 1); nx++)
                {
                    var other = ny * source.Width + nx;
                    if (closest[other] < 0 || isMixed[other]) continue;
                    var otherDistance = Distance(labs[i], colors[closest[other]].Lab);
                    if (otherDistance >= distance) continue;
                    distance = otherDistance;
                    best = closest[other];
                }
            }

            to[i] = colors[best].Result;
        }

        return result;
    }

    /// <summary>Squared distance from which a colour is not just another shade of the closest one.</summary>
    public const float MixedDistance = 0.0025f;

    /// <summary>Returns a function that finds the closest colour of the palette.</summary>
    public static Func<uint, uint> ClosestColor(IReadOnlyList<PaletteColor> palette)
    {
        var colors = palette.Select(color => 0xFF000000 | AdvancedSettings.ParseHex(color.Hex).GetValueOrDefault())
            .Select(color => (Result: color, Lab: ToLab(color))).ToList();
        var known = new Dictionary<uint, uint>();
        return color =>
        {
            if (known.TryGetValue(color, out var result)) return result;
            var lab = ToLab(color);
            return known[color] = colors.MinBy(other => Distance(lab, other.Lab)).Result;
        };
    }

    public static float Distance((float L, float A, float B) a, (float L, float A, float B) b)
    {
        return (a.L - b.L) * (a.L - b.L) + (a.A - b.A) * (a.A - b.A) + (a.B - b.B) * (a.B - b.B);
    }

    /// <summary>Oklab, where distances between colours are close to what the eye sees.</summary>
    public static (float L, float A, float B) ToLab(uint color)
    {
        static float Linear(uint value)
        {
            var c = value / 255f;
            return c <= 0.04045f ? c / 12.92f : MathF.Pow((c + 0.055f) / 1.055f, 2.4f);
        }

        float r = Linear((color >> 16) & 0xFF), g = Linear((color >> 8) & 0xFF), b = Linear(color & 0xFF);
        var l = MathF.Cbrt(0.4122214708f * r + 0.5363325363f * g + 0.0514459929f * b);
        var m = MathF.Cbrt(0.2119034982f * r + 0.6806995451f * g + 0.1073969566f * b);
        var s = MathF.Cbrt(0.0883024619f * r + 0.2817188376f * g + 0.6299787005f * b);
        return (0.2104542553f * l + 0.7936177850f * m - 0.0040720468f * s,
            1.9779984951f * l - 2.4285922050f * m + 0.4505937099f * s,
            0.0259040371f * l + 0.7827717662f * m - 0.8086757660f * s);
    }

    /// <summary>Average colour (RRGGBB) of the source pixels that will be drawn.</summary>
    public static string GetDrawnColorHex(SKBitmap source, SKBitmap processed)
    {
        long r = 0, g = 0, b = 0, count = 0;
        if (source.Width == processed.Width && source.Height == processed.Height)
        {
            var src = source.GetPixelSpan();
            var mask = processed.GetPixelSpan();
            for (var i = 0; i < src.Length; i += 4)
            {
                if (mask[i] >= 127) continue;
                b += src[i];
                g += src[i + 1];
                r += src[i + 2];
                count++;
            }
        }

        return count == 0 ? "000000" : $"{r / count:X2}{g / count:X2}{b / count:X2}";
    }

    /// <summary>Converts any decoded image to the Bgra8888 layout that the rest of the code expects.</summary>
    public static SKBitmap NormalizeColor(this SKBitmap source)
    {
        if (source.ColorType == SKColorType.Bgra8888) return source;

        SKBitmap output = new(new SKImageInfo(source.Width, source.Height, SKColorType.Bgra8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(output))
        {
            canvas.Clear(SKColors.Transparent);
            canvas.DrawBitmap(source, 0, 0);
        }

        source.Dispose();
        return output;
    }

    public class Filters
    {
        public byte AlphaThreshold = 127;
        public byte MaxThreshold = 127;
        public byte MinThreshold = 0;
        
        public bool Crosshatch = false;
        public bool DiagCrosshatch = false;
        public int HorizontalLines = 0;
        public int VerticalLines = 0;
        
        public bool Invert = false;
        public bool Outline = false;

        public int BorderAdvanced = 0;
        public int OutlineAdvanced = 0;
        public int InlineAdvanced = 0;
        public int InlineBorderAdvanced = 0;
        public int ErosionAdvanced = 0;

        /// <summary>Turns a photo into a line drawing. 0 is off, 100 keeps the most details.</summary>
        public int LineArt = 0;
        public bool Dither = false;

        /// <summary>How crooked the lines get, 0 to 100. See <see cref="Autodraw.HandDrawn" />.</summary>
        public int HandDrawn = 0;

        public Filters Copy()
        {
            return (Filters)MemberwiseClone();
        }
    }

    public class Pattern
    {
        public int Height = 2;
        public string Pat = "0 0\n0 0";
        public int Width = 2;
    }
}