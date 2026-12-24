using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia;
using SkiaSharp;

namespace Autodraw;

public enum ImageTurn
{
    Left,
    Right,
    Mirror,
    Flip
}

/// <summary>
///     What the user erased and drew by hand. It is kept apart from the image, so that it survives when the image is
///     processed again with other settings.
/// </summary>
public class EditLayer
{
    /// <summary>Marks an erased pixel. It is not a visible colour, zero means that a pixel was not edited.</summary>
    public const uint Erased = 1;

    public const uint Black = 0xFF000000, White = 0xFFFFFFFF;

    private readonly uint[] _pixels;
    public readonly int Width, Height;

    public EditLayer(int width, int height) : this(new uint[width * height], width, height)
    {
    }

    private EditLayer(uint[] pixels, int width, int height)
    {
        _pixels = pixels;
        Width = width;
        Height = height;
    }

    public long Bytes => _pixels.LongLength * 4;

    public EditLayer Clone()
    {
        return new EditLayer((uint[])_pixels.Clone(), Width, Height);
    }

    public EditLayer Resize(int width, int height)
    {
        if (width == Width && height == Height) return this;
        var result = new EditLayer(width, height);
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
            result._pixels[y * width + x] = _pixels[(int)((y + 0.5) * Height / height) * Width + (int)((x + 0.5) * Width / width)];
        return result;
    }

    public EditLayer Crop(PixelRect area)
    {
        var result = new EditLayer(area.Width, area.Height);
        for (var y = 0; y < area.Height; y++)
            Array.Copy(_pixels, (area.Y + y) * Width + area.X, result._pixels, y * area.Width, area.Width);
        return result;
    }

    public EditLayer Turn(ImageTurn turn)
    {
        return KeepsSize(turn)
            ? new EditLayer(Turn(_pixels, Width, Height, turn), Width, Height)
            : new EditLayer(Turn(_pixels, Width, Height, turn), Height, Width);
    }

    public static bool KeepsSize(ImageTurn turn)
    {
        return turn is ImageTurn.Mirror or ImageTurn.Flip;
    }

    private static uint[] Turn(ReadOnlySpan<uint> source, int width, int height, ImageTurn turn)
    {
        var result = new uint[source.Length];
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var target = turn switch
            {
                ImageTurn.Left => (width - 1 - x) * height + y,
                ImageTurn.Right => x * height + height - 1 - y,
                ImageTurn.Flip => (height - 1 - y) * width + x,
                _ => y * width + width - 1 - x
            };
            result[target] = source[y * width + x];
        }

        return result;
    }

    /// <summary>Returns a turned copy of the image.</summary>
    public static SKBitmap Turn(SKBitmap image, ImageTurn turn)
    {
        var pixels = Turn(MemoryMarshal.Cast<byte, uint>(image.GetPixelSpan()), image.Width, image.Height, turn);
        var (width, height) = KeepsSize(turn) ? (image.Width, image.Height) : (image.Height, image.Width);
        var result = new SKBitmap(image.Info.WithSize(width, height));
        pixels.CopyTo(Pixels(result));
        return result;
    }

    /// <summary>The size that a rotated image needs, so that no corner is cut off.</summary>
    public static PixelSize RotatedSize(int width, int height, double angle)
    {
        var (sin, cos) = Direction(angle);
        return new PixelSize(Math.Max(1, (int)Math.Ceiling(width * Math.Abs(cos) + height * Math.Abs(sin) - 0.01)),
            Math.Max(1, (int)Math.Ceiling(width * Math.Abs(sin) + height * Math.Abs(cos) - 0.01)));
    }

    private static (double Sin, double Cos) Direction(double angle)
    {
        // Rounded, so that 90 degrees gives exactly 0 and 1.
        var radians = angle * Math.PI / 180;
        return (Math.Round(Math.Sin(radians), 12), Math.Round(Math.Cos(radians), 12));
    }

    /// <summary>Rotates clockwise. The new corners are empty.</summary>
    public EditLayer Rotate(double angle)
    {
        var size = RotatedSize(Width, Height, angle);
        return new EditLayer(Rotate(_pixels, Width, Height, size, angle, false), size.Width, size.Height);
    }

    /// <summary>Returns a copy of the image that is rotated clockwise. The new corners are transparent.</summary>
    public static SKBitmap Rotate(SKBitmap image, double angle)
    {
        var size = RotatedSize(image.Width, image.Height, angle);
        var pixels = Rotate(Pixels(image).ToArray(), image.Width, image.Height, size, angle, true);
        // The corners need transparency, also in an image that had none.
        var result = new SKBitmap(new SKImageInfo(size.Width, size.Height, image.ColorType,
            image.AlphaType == SKAlphaType.Opaque ? SKAlphaType.Premul : image.AlphaType));
        pixels.CopyTo(Pixels(result));
        return result;
    }

    /// <param name="smooth">Mixes neighbouring pixels. Edits by hand have markers that cannot be mixed.</param>
    private static uint[] Rotate(uint[] source, int width, int height, PixelSize size, double angle, bool smooth)
    {
        var (sin, cos) = Direction(angle);
        var result = new uint[size.Width * size.Height];
        Parallel.For(0, size.Height, row =>
        {
            var dy = row + 0.5 - size.Height / 2d;
            for (var column = 0; column < size.Width; column++)
            {
                var dx = column + 0.5 - size.Width / 2d;
                var x = dx * cos + dy * sin + width / 2d;
                var y = dy * cos - dx * sin + height / 2d;
                // The edge stays sharp. Mixing it with the empty corner would draw a thin frame.
                if (x < 0 || y < 0 || x >= width || y >= height) continue;
                result[row * size.Width + column] = smooth
                    ? Mix(source, width, height, x - 0.5, y - 0.5)
                    : source[(int)y * width + (int)x];
            }
        });
        return result;
    }

    private static uint Mix(uint[] source, int width, int height, double x, double y)
    {
        int left = (int)Math.Floor(x), top = (int)Math.Floor(y);
        int partX = (int)Math.Round((x - left) * 256), partY = (int)Math.Round((y - top) * 256);
        int x0 = Math.Clamp(left, 0, width - 1), x1 = Math.Clamp(left + 1, 0, width - 1);
        int y0 = Math.Clamp(top, 0, height - 1) * width, y1 = Math.Clamp(top + 1, 0, height - 1) * width;
        uint a = source[y0 + x0], b = source[y0 + x1], c = source[y1 + x0], d = source[y1 + x1];
        if (a == b && a == c && a == d) return a;
        uint result = 0;
        for (var shift = 0; shift < 32; shift += 8)
        {
            var upper = ((a >> shift) & 0xFF) * (256 - partX) + ((b >> shift) & 0xFF) * partX;
            var lower = ((c >> shift) & 0xFF) * (256 - partX) + ((d >> shift) & 0xFF) * partX;
            result |= (uint)((upper * (256 - partY) + lower * partY + 32768) >> 16) << shift;
        }

        return result;
    }

    public static SKBitmap Crop(SKBitmap image, PixelRect area)
    {
        var result = new SKBitmap(image.Info.WithSize(area.Width, area.Height));
        var source = Pixels(image);
        var target = Pixels(result);
        for (var y = 0; y < area.Height; y++)
            source.Slice((area.Y + y) * image.Width + area.X, area.Width).CopyTo(target[(y * area.Width)..]);
        return result;
    }

    /// <summary>The pixels as 0xAARRGGBB. All images in the app use the Bgra8888 layout.</summary>
    public static unsafe Span<uint> Pixels(SKBitmap image)
    {
        return new Span<uint>(image.GetPixels().ToPointer(), image.Width * image.Height);
    }

    /// <summary>Paints a round line and returns the area that changed.</summary>
    public PixelRect Paint(Point from, Point to, int size, uint value)
    {
        var radius = size / 2d;
        var left = Math.Clamp((int)(Math.Min(from.X, to.X) - radius), 0, Width - 1);
        var top = Math.Clamp((int)(Math.Min(from.Y, to.Y) - radius), 0, Height - 1);
        var right = Math.Clamp((int)(Math.Max(from.X, to.X) + radius), 0, Width - 1);
        var bottom = Math.Clamp((int)(Math.Max(from.Y, to.Y) + radius), 0, Height - 1);

        var line = to - from;
        var length = line.X * line.X + line.Y * line.Y;
        // A bit more than half a pixel, so that the thinnest brush leaves no gaps.
        var reach = Math.Max(radius, 0.71);
        for (var y = top; y <= bottom; y++)
        for (var x = left; x <= right; x++)
        {
            // Distance between the centre of the pixel and the closest point of the line.
            double px = x + 0.5 - from.X, py = y + 0.5 - from.Y;
            var along = length == 0 ? 0 : Math.Clamp((px * line.X + py * line.Y) / length, 0, 1);
            double dx = px - along * line.X, dy = py - along * line.Y;
            if (dx * dx + dy * dy <= reach * reach) _pixels[y * Width + x] = value;
        }

        if (size == 1) Set(from, value);
        return new PixelRect(left, top, right - left + 1, bottom - top + 1);
    }

    private void Set(Point at, uint value)
    {
        int x = (int)at.X, y = (int)at.Y;
        if (x >= 0 && y >= 0 && x < Width && y < Height) _pixels[y * Width + x] = value;
    }

    public void Erase(IEnumerable<int> cells)
    {
        foreach (var cell in cells) _pixels[cell] = Erased;
    }

    /// <summary>Copies the area from the image without edits to the visible image, and applies the edits.</summary>
    /// <param name="pencil">Turns the colour of the pencil into one that the image can contain.</param>
    public void Apply(SKBitmap source, SKBitmap target, PixelRect area, uint erased, Func<uint, uint> pencil)
    {
        var from = Pixels(source);
        var to = Pixels(target);
        for (var y = area.Y; y < area.Bottom; y++)
        for (var x = area.X; x < area.Right; x++)
        {
            var i = y * Width + x;
            to[i] = _pixels[i] switch { 0 => from[i], Erased => erased, var color => pencil(color) };
        }
    }

    /// <summary>The connected pixels, also diagonally, with the same colour as the pixel at this position.</summary>
    public static List<int> FindPiece(ReadOnlySpan<uint> pixels, int width, int height, int start, bool[] seen)
    {
        var color = pixels[start];
        var piece = new List<int> { start };
        seen[start] = true;
        for (var i = 0; i < piece.Count; i++)
        {
            int cx = piece[i] % width, cy = piece[i] / width;
            for (var y = Math.Max(0, cy - 1); y <= Math.Min(height - 1, cy + 1); y++)
            for (var x = Math.Max(0, cx - 1); x <= Math.Min(width - 1, cx + 1); x++)
            {
                var next = y * width + x;
                if (seen[next] || pixels[next] != color) continue;
                seen[next] = true;
                piece.Add(next);
            }
        }

        return piece;
    }
}
