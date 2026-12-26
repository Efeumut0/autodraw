using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using SkiaSharp;

namespace Autodraw;

/// <summary>Turns typed text into an image.</summary>
public partial class TextPrompt : Window
{
    public TextPrompt()
    {
        InitializeComponent();
        var fonts = SKFontManager.Default.FontFamilies.Where(name => !name.StartsWith('@')).Distinct().Order().ToList();
        FontSelection.ItemsSource = fonts;
        FontSelection.SelectedItem = new[] { Config.GetEntry("textFont"), "Arial" }.FirstOrDefault(name => name is not null && fonts.Contains(name)) ??
                                     fonts.FirstOrDefault();

        NumberWheel.Attach(SizeInput, 8, 1000, 2, 64);
        CloseButton.Click += (_, _) => Close();
        CreateButton.Click += (_, _) => Create();
        Opened += (_, _) => MessageInput.Focus();
        PointerPressed += (_, e) =>
        {
            if (e.GetPosition(this).Y <= 20 && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e);
        };
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) Close();
        };
    }

    private void Create()
    {
        if (string.IsNullOrWhiteSpace(MessageInput.Text))
        {
            MessageInput.Focus();
            return;
        }

        var font = FontSelection.SelectedItem as string;
        if (font is not null) Config.SetEntry("textFont", font);
        MainWindow.CurrentMainWindow?.OpenImage(ImageTools.FromText(MessageInput.Text, font,
            Utils.ParseNumber(SizeInput.Text, 8, 1000, 64), BoldCheckbox.IsChecked == true));
        Close();
    }
}
