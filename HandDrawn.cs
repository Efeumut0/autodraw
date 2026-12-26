using System;
using System.Threading.Tasks;
using SkiaSharp;

namespace Autodraw;

/// <summary>Bends an image that is ready to be drawn, so that its lines look like they were drawn by hand.</summary>
public static class HandDrawn
{
    // Parts of the longer side of the image, so that it looks the same in every size. With these numbers, neighbouring
    // pixels never swap their places.
    private const float SwayCell = 1 / 8f, SwayReach = 0.02f, WobbleCell = 1 / 28f, WobbleReach = 0.004f;

    /// <param name="image">Is not changed.</param>
    /// <param name="strength">0 to 100.</param>
    /// <param name="black">True for a black and white image, false for one with colours and transparent parts.</param>
    public static unsafe SKBitmap Bend(SKBitmap image, int strength, bool black)
    {
        int width = image.Width, height = image.Height;
        var result = new SKBitmap(image.Info);
        var from = (uint*)image.GetPixels().ToPointer();
        var to = (uint*)result.GetPixels().ToPointer();
        var side = Math.Max(width, height);
        float sway = side * SwayReach * strength / 100, wobble = side * WobbleReach * strength / 100;

        Parallel.For(0, height, y =>
        {
            for (var x = 0; x < width; x++)
            {
                float u = x / (side * SwayCell), v = y / (side * SwayCell), s = x / (side * WobbleCell), t = y / (side * WobbleCell);
                var atX = x + Noise(u, v, 1) * sway + Noise(s, t, 2) * wobble;
                var atY = y + Noise(u, v, 3) * sway + Noise(s, t, 4) * wobble;

                // A line of one pixel would get holes where the image is squeezed. So the pixels next to it count too.
                var pixel = Get(atX, atY);
                for (var i = 0; i < 4 && IsEmpty(pixel); i++)
                    pixel = Get(atX + (i % 2 == 0 ? -0.25f : 0.25f), atY + (i < 2 ? -0.25f : 0.25f));
                to[y * width + x] = pixel;
            }
        });
        return result;

        uint Get(float x, float y)
        {
            return from[Math.Clamp((int)MathF.Round(y), 0, height - 1) * width + Math.Clamp((int)MathF.Round(x), 0, width - 1)];
        }

        bool IsEmpty(uint pixel)
        {
            return black ? (pixel & 0xFF) >= 127 : pixel >> 24 == 0;
        }
    }

    /// <summary>A smooth random number from -1 to 1. Always the same for the same place, so the preview shows what is drawn.</summary>
    private static float Noise(float x, float y, int seed)
    {
        int left = (int)MathF.Floor(x), top = (int)MathF.Floor(y);
        float alongX = Smooth(x - left), alongY = Smooth(y - top);
        var above = float.Lerp(Corner(left, top, seed), Corner(left + 1, top, seed), alongX);
        var below = float.Lerp(Corner(left, top + 1, seed), Corner(left + 1, top + 1, seed), alongX);
        return float.Lerp(above, below, alongY);
    }

    private static float Smooth(float part)
    {
        return part * part * (3 - 2 * part);
    }

    private static float Corner(int x, int y, int seed)
    {
        unchecked
        {
            var hash = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
            hash = (hash ^ (hash >> 13)) * 1103515245;
            hash ^= hash >> 16;
            return (hash & 0xFFFF) / 32767.5f - 1;
        }
    }
}
