using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Autodraw;

/// <summary>
///     The part of a config file that older versions of AutoDraw do not know. It is stored as JSON in a line of its own,
///     after the lines with the plain numbers, so that old and new versions can read each other's files.
/// </summary>
public class SavedSettings
{
    public int Algorithm { get; set; }

    public bool Invert { get; set; }
    public bool Outline { get; set; }
    public bool Crosshatch { get; set; }
    public bool DiagCrosshatch { get; set; }
    public int HorizontalLines { get; set; }
    public int VerticalLines { get; set; }
    public int Border { get; set; }
    public int OutlineAdvanced { get; set; }
    public int InlineAdvanced { get; set; }
    public int InlineBorder { get; set; }
    public int Erosion { get; set; }
    public int LineArt { get; set; }
    public bool Dither { get; set; }
    public int HandDrawn { get; set; }
    public bool Koleative { get; set; }

    /// <summary>How human-like the mouse moves in Koleative, 0 to 100. See <see cref="Autodraw.HumanMouse" />.</summary>
    public int HumanLevel { get; set; }
    public GameMode? FreeDrawMode { get; set; }

    // An earlier build saved this mode under its own name while it did nothing yet.
    [JsonProperty("KoleativeLines")]
    public GameMode? KoleativeMode { get; set; }

    public List<SavedAction> Actions { get; set; } = new();

    /// <summary>Null in files from before the Advanced tab existed.</summary>
    public AdvancedSettings? Advanced { get; set; }

    public string Serialize()
    {
        return JsonConvert.SerializeObject(this, Formatting.None);
    }

    /// <exception cref="JsonException">The text is damaged.</exception>
    public static SavedSettings Parse(string json)
    {
        var settings = JsonConvert.DeserializeObject<SavedSettings>(json) ?? throw new JsonException("No settings found.");
        settings.Actions = settings.Actions?.Where(action => action is not null).ToList() ?? new List<SavedAction>();
        return settings;
    }
}

public class SavedAction
{
    [JsonConverter(typeof(StringEnumConverter))]
    public InputAction.ActionType Type { get; set; }

    public float? X { get; set; }
    public float? Y { get; set; }
    public string? Data { get; set; }
    public int Delay { get; set; } = InputAction.DefaultDelay;
    public int Speed { get; set; }

    public static SavedAction From(InputAction action)
    {
        return new SavedAction
        {
            Type = action.Action, X = action.Position?.X, Y = action.Position?.Y, Data = action.Data,
            Delay = action.Delay, Speed = action.Speed
        };
    }

    public InputAction ToAction()
    {
        object? data = X is { } x && Y is { } y ? new Vector2(x, y) : Data;
        return new InputAction(Type, data) { Delay = Delay, Speed = Speed };
    }
}
