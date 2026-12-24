using System;
using System.Collections.Generic;
using System.ComponentModel;
using Avalonia.Data;

namespace Autodraw;

/// <summary>
///     Texts of the interface. The language can be changed while the app is running, everything bound with
///     <see cref="T" /> updates by itself. The texts are in Loc.Texts.cs.
/// </summary>
public partial class Loc : INotifyPropertyChanged
{
    public static readonly Loc Instance = new();

    private static bool _turkish = LoadLanguage();

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Raised after the language changed, for texts that are set from code.</summary>
    public static event Action? Changed;

    public string this[string key] => Get(key);

    /// <summary>"tr" or "en"</summary>
    public static string Language => _turkish ? "tr" : "en";

    private static bool LoadLanguage()
    {
        // English until the user picks a language.
        return Config.GetEntry("userlang") == "tr";
    }

    public static string Get(string key)
    {
        if (!Texts.TryGetValue(key, out var text)) return key;
        return _turkish ? text.Tr : text.En;
    }

    public static string Get(string key, params object[] args)
    {
        return string.Format(Get(key), args);
    }

    /// <summary>A length of time that is easy to read, for example "2 min 5 s".</summary>
    public static string Duration(double milliseconds)
    {
        var seconds = (long)Math.Ceiling(Math.Max(0, milliseconds) / 1000);
        if (seconds < 60) return Get("Seconds", seconds);
        return seconds < 3600
            ? Get("MinutesSeconds", seconds / 60, seconds % 60)
            : Get("HoursMinutes", seconds / 3600, seconds % 3600 / 60);
    }

    public static void ToggleLanguage()
    {
        _turkish = !_turkish;
        Config.SetEntry("userlang", Language);
        Instance.PropertyChanged?.Invoke(Instance, new PropertyChangedEventArgs("Item"));
        Instance.PropertyChanged?.Invoke(Instance, new PropertyChangedEventArgs("Item[]"));
        Changed?.Invoke();
    }
}

/// <summary>XAML usage: Content="{local:T Key}"</summary>
public class T
{
    private readonly string _key;

    public T(string key)
    {
        _key = key;
    }

    public Binding ProvideValue()
    {
        return new Binding($"[{_key}]") { Source = Loc.Instance, Mode = BindingMode.OneWay };
    }
}
