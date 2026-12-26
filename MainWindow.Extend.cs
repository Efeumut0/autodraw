using System;
using Avalonia;
using SkiaSharp;

namespace Autodraw;

// Making the image larger with the AI window.
public partial class MainWindow
{
    public bool HasImage => _rawBitmap is not null;

    /// <summary>A copy of the opened image with everything that was erased or drawn by hand.</summary>
    public SKBitmap? CopyImage()
    {
        if (_rawBitmap is null) return null;
        var copy = _rawBitmap.Copy();
        _edits?.Resize(copy.Width, copy.Height).Apply(_rawBitmap, copy, new PixelRect(0, 0, copy.Width, copy.Height), EditLayer.White, color => color);
        return copy;
    }

    /// <summary>Marks the image that is open now, to notice if another one was opened in the meantime.</summary>
    public object? CurrentImage => _rawBitmap;

    /// <summary>Replaces the image with a larger version of it. This can be undone.</summary>
    public void ShowExtended(SKBitmap image)
    {
        if (_rawBitmap is null || _preFxBitmap is null)
        {
            OpenImage(image);
            return;
        }

        // The old part keeps its size on the screen.
        double scaleX = (double)_preFxBitmap.Width / _rawBitmap.Width, scaleY = (double)_preFxBitmap.Height / _rawBitmap.Height;
        var limit = Math.Min(1, MaxImageSize / Math.Max(image.Width * scaleX, image.Height * scaleY));
        SelectTool(EditTool.Move);
        RememberStep();
        _rawBitmap = image.NormalizeColor();
        _edits = null;
        SetLocks(0, 0);
        RebuildImage(Math.Max(1, (int)Math.Round(image.Width * scaleX * limit)), Math.Max(1, (int)Math.Round(image.Height * scaleY * limit)));
        ShowSize();
    }

    private void OpenAi(bool extend)
    {
        if (_aiPrompt is null)
        {
            _aiPrompt = new OpenAIPrompt();
            _aiPrompt.Closed += (_, _) => _aiPrompt = null;
            _aiPrompt.Show();
        }

        _aiPrompt.ShowMode(extend);
        _aiPrompt.Activate();
    }
}
