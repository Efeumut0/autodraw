using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Newtonsoft.Json;

namespace Autodraw;

public class ScreenPoint
{
    public float X { get; set; }
    public float Y { get; set; }

    public static ScreenPoint From(Vector2 position)
    {
        return new ScreenPoint { X = position.X, Y = position.Y };
    }

    public Vector2 ToVector()
    {
        return new Vector2(X, Y);
    }
}

public class PaletteColor
{
    public string Hex { get; set; } = "000000";

    /// <summary>Where the colour is clicked on the screen.</summary>
    public ScreenPoint? Position { get; set; }
}

/// <summary>The values of the Advanced tab. They are only used while the tab is switched on.</summary>
public class AdvancedSettings
{
    public const int DefaultToolDelay = 150, DefaultFillArea = 400;

    public bool UseColors { get; set; } = true;
    public List<PaletteColor> Palette { get; set; } = new();
    public bool SkipBackground { get; set; } = true;
    public string Background { get; set; } = "FFFFFF";
    public int ToolDelay { get; set; } = DefaultToolDelay;

    /// <summary>Thickness of the brush in the target app, in pixels.</summary>
    public int BrushSize { get; set; } = 1;

    public bool UseBucket { get; set; }
    public ScreenPoint? Brush { get; set; }
    public ScreenPoint? Bucket { get; set; }
    public int FillArea { get; set; } = DefaultFillArea;

    /// <summary>Loads the settings, or returns the default ones if the text is missing or damaged.</summary>
    public static AdvancedSettings Load(string? json)
    {
        try
        {
            return (string.IsNullOrEmpty(json) ? null : JsonConvert.DeserializeObject<AdvancedSettings>(json))?.Checked() ??
                   new AdvancedSettings();
        }
        catch (JsonException ex)
        {
            Utils.Log(ex);
            return new AdvancedSettings();
        }
    }

    public string Serialize()
    {
        return JsonConvert.SerializeObject(this, Formatting.None);
    }

    /// <summary>Removes values that a file can contain, but that the app cannot use.</summary>
    public AdvancedSettings Checked()
    {
        Palette = Palette?.Where(color => color is not null && ParseHex(color.Hex) is not null).ToList() ?? new List<PaletteColor>();
        if (ParseHex(Background) is null) Background = "FFFFFF";
        ToolDelay = Math.Clamp(ToolDelay, 0, 10_000);
        BrushSize = Math.Clamp(BrushSize, 1, 100);
        FillArea = Math.Clamp(FillArea, 10, 1_000_000);
        return this;
    }

    /// <summary>Reads RRGGBB, with or without a leading #.</summary>
    public static uint? ParseHex(string? text)
    {
        text = text?.Trim().TrimStart('#');
        return text?.Length == 6 && uint.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;
    }
}
