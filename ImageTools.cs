using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using SkiaSharp;

namespace Autodraw;

/// <summary>Other ways to get an image, and to prepare one for drawing.</summary>
public static class ImageTools
{
    private const int MaxDownload = 30 << 20;

    private static readonly Lazy<HttpClient> Client = new(() =>
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20), MaxResponseContentBufferSize = MaxDownload };
        // Some sites refuse requests without a name.
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; image viewer)");
        return client;
    });

    /// <summary>Opens an image the right way up. Phones save photos sideways and only note how to turn them.</summary>
    public static SKBitmap? Decode(byte[] data)
    {
        using var stream = new MemoryStream(data);
        using var codec = SKCodec.Create(stream);
        if (codec is null) return null;
        var image = SKBitmap.Decode(codec)?.NormalizeColor();
        if (image is null) return null;

        // Every orientation is a mirrored or plain image that is turned up to two times.
        (bool Mirror, ImageTurn[] Turns) steps = codec.EncodedOrigin switch
        {
            SKEncodedOrigin.TopRight => (true, Array.Empty<ImageTurn>()),
            SKEncodedOrigin.BottomRight => (false, new[] { ImageTurn.Right, ImageTurn.Right }),
            SKEncodedOrigin.BottomLeft => (true, new[] { ImageTurn.Right, ImageTurn.Right }),
            SKEncodedOrigin.LeftTop => (true, new[] { ImageTurn.Left }),
            SKEncodedOrigin.RightTop => (false, new[] { ImageTurn.Right }),
            SKEncodedOrigin.RightBottom => (true, new[] { ImageTurn.Right }),
            SKEncodedOrigin.LeftBottom => (false, new[] { ImageTurn.Left }),
            _ => (false, Array.Empty<ImageTurn>())
        };
        foreach (var turn in steps.Mirror ? steps.Turns.Prepend(ImageTurn.Mirror) : steps.Turns)
        {
            var turned = EditLayer.Turn(image, turn);
            image.Dispose();
            image = turned;
        }

        return image;
    }

    /// <summary>The clipboard holds bitmaps without the header that a file starts with. This adds it.</summary>
    public static byte[]? AddBitmapHeader(byte[] data)
    {
        if (data.Length < 40) return null;
        var headerSize = BitConverter.ToInt32(data, 0);
        int bits = BitConverter.ToInt16(data, 14), compression = BitConverter.ToInt32(data, 16), colors = BitConverter.ToInt32(data, 32);
        if (headerSize < 40 || headerSize > data.Length) return null;
        if (colors == 0 && bits <= 8) colors = 1 << bits;
        // Old headers are followed by the positions of the colours in a pixel.
        var masks = headerSize > 40 ? 0 : compression switch { 3 => 12, 6 => 16, _ => 0 };
        var pixels = 14L + headerSize + masks + colors * 4L;
        if (colors < 0 || pixels > 14L + data.Length) return null;

        var file = new byte[14 + data.Length];
        file[0] = (byte)'B';
        file[1] = (byte)'M';
        BitConverter.GetBytes(file.Length).CopyTo(file, 2);
        BitConverter.GetBytes((int)pixels).CopyTo(file, 10);
        data.CopyTo(file, 14);
        return file;
    }

    /// <summary>True for a web address, or for an image that is written as text.</summary>
    public static bool IsAddress(string? text)
    {
        text = text?.Trim();
        return text is not null && (text.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase) ||
                                    (Uri.TryCreate(text, UriKind.Absolute, out var address) &&
                                     (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps)));
    }

    public static async Task<byte[]> Download(string address)
    {
        address = address.Trim();
        if (!address.StartsWith("data:", StringComparison.OrdinalIgnoreCase)) return await Client.Value.GetByteArrayAsync(address);
        var start = address.IndexOf(";base64,", StringComparison.OrdinalIgnoreCase);
        if (start < 0) throw new FormatException("Only base64 images are supported.");
        return Convert.FromBase64String(address[(start + 8)..]);
    }

    /// <summary>Writes black text on a white image.</summary>
    public static SKBitmap FromText(string text, string? family, int size, bool bold)
    {
        const int margin = 4;
        using var typeface = SKTypeface.FromFamilyName(family, bold ? SKFontStyle.Bold : SKFontStyle.Normal);
        using var paint = new SKPaint { Typeface = typeface, TextSize = size, IsAntialias = true, Color = SKColors.Black };
        var lines = text.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n').Select(line => line.Replace("\t", "    ")).ToList();
        var metrics = paint.FontMetrics;
        var height = metrics.Descent - metrics.Ascent;
        // Slanted letters can reach over the measured width.
        var width = lines.Max(line => paint.MeasureText(line)) + size * 0.2f;
        var image = new SKBitmap(Math.Clamp((int)Math.Ceiling(width) + 2 * margin, 1, 4096),
            Math.Clamp((int)Math.Ceiling(height + (lines.Count - 1) * paint.FontSpacing) + 2 * margin, 1, 4096));
        using var canvas = new SKCanvas(image);
        canvas.Clear(SKColors.White);
        for (var i = 0; i < lines.Count; i++)
            canvas.DrawText(lines[i], margin + size * 0.1f, margin - metrics.Ascent + i * paint.FontSpacing, paint);
        return image;
    }

    /// <summary>Brightness of every pixel on a white page. Pixels that are too transparent are white.</summary>
    private static float[] Brightness(SKBitmap source, byte alphaThreshold)
    {
        var pixels = EditLayer.Pixels(source);
        var result = new float[pixels.Length];
        for (var i = 0; i < pixels.Length; i++)
        {
            var alpha = pixels[i] >> 24;
            var sum = ((pixels[i] >> 16) & 0xFF) + ((pixels[i] >> 8) & 0xFF) + (pixels[i] & 0xFF);
            result[i] = alpha < Math.Max(1u, alphaThreshold) ? 255 : Math.Min(255, sum / 3f + 255 - alpha);
        }

        return result;
    }

    /// <summary>The average around every pixel. Takes the same time for every radius.</summary>
    private static float[] Blur(float[] values, int width, int height, int radius)
    {
        var sums = new double[(width + 1) * (height + 1)];
        for (var y = 0; y < height; y++)
        {
            double row = 0;
            for (var x = 0; x < width; x++)
            {
                row += values[y * width + x];
                sums[(y + 1) * (width + 1) + x + 1] = sums[y * (width + 1) + x + 1] + row;
            }
        }

        var result = new float[values.Length];
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            int left = Math.Max(0, x - radius), right = Math.Min(width, x + radius + 1);
            int top = Math.Max(0, y - radius), bottom = Math.Min(height, y + radius + 1);
            var sum = sums[bottom * (width + 1) + right] - sums[top * (width + 1) + right] -
                sums[bottom * (width + 1) + left] + sums[top * (width + 1) + left];
            result[y * width + x] = (float)(sum / ((right - left) * (bottom - top)));
        }

        return result;
    }

    /// <summary>Keeps what is darker than its surroundings, so that a photo with shadows becomes a line drawing.</summary>
    /// <param name="strength">1 keeps only the clearest lines, 100 keeps nearly every detail.</param>
    public static SKBitmap LineArt(SKBitmap source, int strength, byte alphaThreshold)
    {
        int width = source.Width, height = source.Height;
        var brightness = Brightness(source, alphaThreshold);
        var smooth = Blur(brightness, width, height, 1);
        var surroundings = Blur(brightness, width, height, Math.Clamp(Math.Max(width, height) / 60, 3, 20));
        var needed = 41 - 0.39f * Math.Clamp(strength, 1, 100);

        var result = new SKBitmap(width, height);
        var pixels = EditLayer.Pixels(result);
        for (var i = 0; i < pixels.Length; i++)
            pixels[i] = surroundings[i] - smooth[i] > needed ? EditLayer.Black : EditLayer.White;
        return result;
    }

    /// <summary>Shows shades of grey with black dots that are more or less dense (Floyd-Steinberg).</summary>
    public static SKBitmap Dither(SKBitmap source, byte alphaThreshold)
    {
        int width = source.Width, height = source.Height;
        var values = Brightness(source, alphaThreshold);
        var result = new SKBitmap(width, height);
        var pixels = EditLayer.Pixels(result);
        for (var y = 0; y < height; y++)
        for (var step = 0; step < width; step++)
        {
            // Every other line goes backwards, otherwise the dots form diagonal lines.
            var direction = y % 2 == 0 ? 1 : -1;
            var x = direction == 1 ? step : width - 1 - step;
            var i = y * width + x;
            var white = values[i] >= 127.5f;
            pixels[i] = white ? EditLayer.White : EditLayer.Black;
            Spread(width, height, x, y, direction, values[i] - (white ? 255 : 0), (at, part) => values[at] += part);
        }

        return result;
    }

    /// <summary>Mixes the colours of the palette with dots. Skipped pixels become transparent.</summary>
    public static SKBitmap Dither(SKBitmap source, IReadOnlyList<PaletteColor> palette, uint? background, byte alphaThreshold)
    {
        int width = source.Width, height = source.Height;
        var colors = palette.Select(color => (Rgb: AdvancedSettings.ParseHex(color.Hex).GetValueOrDefault(), color.Skip)).ToList();
        if (background is { } canvas) colors.Insert(0, (canvas, true));
        var labs = colors.Select(color => ImageProcessing.ToLab(color.Rgb)).ToArray();
        var known = new Dictionary<uint, int>();

        var from = EditLayer.Pixels(source).ToArray();
        var values = new float[from.Length * 3];
        for (var i = 0; i < from.Length; i++)
        for (var c = 0; c < 3; c++)
            values[i * 3 + c] = Math.Min(255, ((from[i] >> (16 - 8 * c)) & 0xFF) + 255 - (from[i] >> 24));

        var result = new SKBitmap(width, height);
        var pixels = EditLayer.Pixels(result);
        for (var y = 0; y < height; y++)
        for (var step = 0; step < width; step++)
        {
            var direction = y % 2 == 0 ? 1 : -1;
            var x = direction == 1 ? step : width - 1 - step;
            var i = y * width + x;
            pixels[i] = 0;
            if (from[i] >> 24 < Math.Max(1u, alphaThreshold)) continue;

            uint wanted = 0;
            for (var c = 0; c < 3; c++) wanted = (wanted << 8) | (uint)Math.Clamp(values[i * 3 + c], 0, 255);
            // Nearly the same colour gives the same result, which keeps the number of comparisons small.
            wanted &= 0xFCFCFC;
            if (!known.TryGetValue(wanted, out var best))
            {
                var lab = ImageProcessing.ToLab(wanted | 0x020202);
                known[wanted] = best = Enumerable.Range(0, labs.Length).MinBy(index => ImageProcessing.Distance(lab, labs[index]));
            }

            if (!colors[best].Skip) pixels[i] = 0xFF000000 | colors[best].Rgb;
            for (var c = 0; c < 3; c++)
            {
                var channel = c;
                var error = Math.Clamp(values[i * 3 + c], 0, 255) - ((colors[best].Rgb >> (16 - 8 * c)) & 0xFF);
                Spread(width, height, x, y, direction, error, (at, part) => values[at * 3 + channel] += part);
            }
        }

        return result;
    }

    private static void Spread(int width, int height, int x, int y, int direction, float error, Action<int, float> add)
    {
        void To(int dx, int dy, float share)
        {
            int nx = x + dx * direction, ny = y + dy;
            if (nx >= 0 && nx < width && ny < height) add(ny * width + nx, error * share / 16);
        }

        To(1, 0, 7);
        To(-1, 1, 3);
        To(0, 1, 5);
        To(1, 1, 1);
    }

    /// <summary>Finds the colours that describe the image best, the most common one first (k-means).</summary>
    /// <param name="background">This colour is left out, because it is not drawn anyway.</param>
    public static List<string> FindColors(SKBitmap image, int count, uint? background)
    {
        var pixels = EditLayer.Pixels(image);
        var step = Math.Max(1, pixels.Length / 40_000);
        // An even step can hit the same columns in every row.
        if (step > 1 && image.Width % step == 0) step++;
        var amounts = new Dictionary<uint, int>();
        for (var i = 0; i < pixels.Length; i += step)
            if (pixels[i] >> 24 > 200)
                amounts[pixels[i] & 0xFFFFFF] = amounts.GetValueOrDefault(pixels[i] & 0xFFFFFF) + 1;

        var colors = amounts.Select(entry => (Rgb: entry.Key, Amount: entry.Value, Lab: ImageProcessing.ToLab(entry.Key)))
            .Where(color => background is not { } canvas ||
                            ImageProcessing.Distance(color.Lab, ImageProcessing.ToLab(canvas)) > ImageProcessing.MixedDistance)
            .OrderByDescending(color => color.Amount).ThenBy(color => color.Rgb).ToArray();
        if (colors.Length == 0) return new List<string>();

        // Start with the most common colour, then always take one that is common and unlike the others.
        var centers = new List<(float L, float A, float B)> { colors[0].Lab };
        var distances = colors.Select(color => ImageProcessing.Distance(color.Lab, centers[0])).ToArray();
        while (centers.Count < count)
        {
            var next = Enumerable.Range(0, colors.Length).MaxBy(i => distances[i] * Math.Sqrt(colors[i].Amount));
            if (distances[next] < 0.0004f) break;
            centers.Add(colors[next].Lab);
            for (var i = 0; i < colors.Length; i++)
                distances[i] = Math.Min(distances[i], ImageProcessing.Distance(colors[i].Lab, colors[next].Lab));
        }

        var groups = new int[colors.Length];
        for (var round = 0; round < 12; round++)
        {
            var sums = new (double L, double A, double B, double Amount)[centers.Count];
            for (var i = 0; i < colors.Length; i++)
            {
                var best = 0;
                for (var c = 1; c < centers.Count; c++)
                    if (ImageProcessing.Distance(colors[i].Lab, centers[c]) < ImageProcessing.Distance(colors[i].Lab, centers[best]))
                        best = c;
                groups[i] = best;
                var (l, a, b) = colors[i].Lab;
                double n = colors[i].Amount;
                sums[best] = (sums[best].L + l * n, sums[best].A + a * n, sums[best].B + b * n, sums[best].Amount + n);
            }

            for (var c = 0; c < centers.Count; c++)
                if (sums[c].Amount > 0)
                    centers[c] = ((float)(sums[c].L / sums[c].Amount), (float)(sums[c].A / sums[c].Amount),
                        (float)(sums[c].B / sums[c].Amount));
        }

        return Enumerable.Range(0, colors.Length).GroupBy(i => groups[i]).Select(group =>
            {
                double total = group.Sum(i => colors[i].Amount);
                var common = colors[group.MaxBy(i => colors[i].Amount)];
                // Drawings have exact colours, and soft edges must not change them. Photos need the average.
                if (common.Amount > total * 0.3) return (common.Rgb, Total: total);
                uint Average(int shift)
                {
                    return (uint)Math.Round(group.Sum(i => (double)((colors[i].Rgb >> shift) & 0xFF) * colors[i].Amount) / total) << shift;
                }

                return (Rgb: Average(16) | Average(8) | Average(0), Total: total);
            })
            .OrderByDescending(color => color.Total).Select(color => $"{color.Rgb:X6}").Distinct().ToList();
    }

    /// <summary>
    ///     The parts of the image that look the same on the screen as before drawing, because the game missed them.
    ///     Null if nothing is missing, or if so much is missing that drawing it again would not help.
    /// </summary>
    public static SKBitmap? FindMissed(SKBitmap image, uint[] before, uint[] after, bool colors, int brushSize)
    {
        static int Difference(uint a, uint b)
        {
            return Math.Abs((int)((a >> 16) & 0xFF) - (int)((b >> 16) & 0xFF)) +
                   Math.Abs((int)((a >> 8) & 0xFF) - (int)((b >> 8) & 0xFF)) + Math.Abs((int)(a & 0xFF) - (int)(b & 0xFF));
        }

        const int same = 30;
        var pixels = EditLayer.Pixels(image).ToArray();
        if (before.Length != pixels.Length || after.Length != pixels.Length) return null;
        var missing = new uint[pixels.Length];
        var expected = 0;
        for (var i = 0; i < pixels.Length; i++)
        {
            if (colors ? pixels[i] == 0 : (pixels[i] & 0xFF) >= 127) continue;
            // White on a white canvas changes nothing.
            if (colors && Difference(pixels[i], before[i]) <= same) continue;
            expected++;
            if (Difference(before[i], after[i]) <= same) missing[i] = 1;
        }

        // The edge of a brush is never exact, so single pixels are normal.
        var smallest = Math.Max(4, brushSize * brushSize / 2);
        var seen = new bool[pixels.Length];
        var result = new SKBitmap(image.Width, image.Height);
        result.Erase(colors ? SKColors.Transparent : SKColors.White);
        var output = EditLayer.Pixels(result);
        var found = 0;
        for (var i = 0; i < missing.Length; i++)
        {
            if (missing[i] == 0 || seen[i]) continue;
            var piece = EditLayer.FindPiece(missing, image.Width, image.Height, i, seen);
            if (piece.Count < smallest) continue;
            found += piece.Count;
            foreach (var cell in piece) output[cell] = pixels[cell];
        }

        if (found > 0 && found <= expected * 0.6) return result;
        result.Dispose();
        return null;
    }
}
