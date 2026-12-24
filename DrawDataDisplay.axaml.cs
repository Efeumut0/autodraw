using System.Linq;
using Avalonia;
using Avalonia.Controls;

namespace Autodraw;

public partial class DrawDataDisplay : Window
{
    public DrawDataDisplay()
    {
        InitializeComponent();
    }

    /// <summary>Moves the window next to the drawing, where it is on the screen and does not cover the drawing.</summary>
    public void PlaceNextTo(PixelRect drawing)
    {
        Position = drawing.BottomRight;
        var screen = Screens.ScreenFromPoint(drawing.Center) ?? Screens.Primary;
        if (screen is null) return;

        var size = PixelSize.FromSize(new Size(Width, Height), screen.Scaling);
        var area = screen.WorkingArea;
        var places = new[]
        {
            drawing.BottomRight,
            new PixelPoint(drawing.Right, drawing.Bottom - size.Height),
            new PixelPoint(drawing.X - size.Width, drawing.Bottom - size.Height),
            new PixelPoint(drawing.Right - size.Width, drawing.Bottom),
            new PixelPoint(drawing.X, drawing.Y - size.Height)
        };
        var free = places.Where(place => area.Contains(place) && area.Contains(place + new PixelPoint(size.Width - 1, size.Height - 1)));
        Position = free.Append(drawing.BottomRight).First();
    }
}