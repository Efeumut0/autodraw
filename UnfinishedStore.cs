using System;
using System.IO;
using Newtonsoft.Json;
using SkiaSharp;

namespace Autodraw;

/// <summary>Keeps a stopped drawing on the disk, so that it can be continued after the app was closed or crashed.</summary>
public static class UnfinishedStore
{
    private class Info
    {
        public string ColorHex { get; set; } = "000000";
        public PlanOptions Options { get; set; } = new();
        public ScreenPoint Position { get; set; } = new();
    }

    private class Progress
    {
        public int Stroke { get; set; }
        public int Point { get; set; }
        public int Strokes { get; set; }
    }

    private static string Folder => Path.Combine(Config.FolderPath, "Unfinished");
    private static string ImagePath => Path.Combine(Folder, "image.png");
    private static string InfoPath => Path.Combine(Folder, "drawing.json");
    private static string ProgressPath => Path.Combine(Folder, "progress.json");

    public static void Save(UnfinishedDrawing drawing)
    {
        Try(() =>
        {
            Directory.CreateDirectory(Folder);
            // Without the progress file, the other two are ignored while they do not belong together.
            File.Delete(ProgressPath);
            using (var data = drawing.Image.Encode(SKEncodedImageFormat.Png, 100))
            using (var stream = File.Create(ImagePath))
            {
                data.SaveTo(stream);
            }

            File.WriteAllText(InfoPath, JsonConvert.SerializeObject(new Info
            {
                ColorHex = drawing.ColorHex, Options = drawing.Options, Position = ScreenPoint.From(drawing.Position)
            }));
            WriteProgress(drawing);
        });
    }

    public static void SaveProgress(UnfinishedDrawing drawing)
    {
        Try(() => WriteProgress(drawing));
    }

    private static void WriteProgress(UnfinishedDrawing drawing)
    {
        // Replaced in one step, so that a crash cannot leave half a file.
        File.WriteAllText(ProgressPath + ".new", JsonConvert.SerializeObject(new Progress
            { Stroke = drawing.Stroke, Point = drawing.Point, Strokes = drawing.Strokes.Count }));
        File.Move(ProgressPath + ".new", ProgressPath, true);
    }

    public static void Delete()
    {
        Try(() =>
        {
            foreach (var path in new[] { ProgressPath, InfoPath, ImagePath })
                if (File.Exists(path)) File.Delete(path);
        });
    }

    /// <summary>Reads the drawing and plans it again. Returns null if there is none, or if it is damaged.</summary>
    public static UnfinishedDrawing? Load()
    {
        UnfinishedDrawing? result = null;
        Try(() =>
        {
            if (!File.Exists(ProgressPath) || !File.Exists(InfoPath) || !File.Exists(ImagePath)) return;
            var progress = JsonConvert.DeserializeObject<Progress>(File.ReadAllText(ProgressPath));
            var info = JsonConvert.DeserializeObject<Info>(File.ReadAllText(InfoPath));
            var image = SKBitmap.Decode(ImagePath)?.NormalizeColor();
            if (progress is null || info is null || image is null) return;

            var plan = DrawPlan.Create(image, info.Options);
            // Another version of the app can plan it differently. Then the saved place means nothing.
            if (plan.Strokes.Count != progress.Strokes || progress.Stroke < 0 || progress.Stroke >= plan.Strokes.Count ||
                progress.Point < 0 || progress.Point >= plan.Strokes[progress.Stroke].Count)
            {
                image.Dispose();
                return;
            }

            result = new UnfinishedDrawing
            {
                Image = image, ColorHex = info.ColorHex, Plan = plan, Options = info.Options,
                Position = info.Position.ToVector(), Stroke = progress.Stroke, Point = progress.Point
            };
        });
        return result;
    }

    private static void Try(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // Drawing works without the file.
            Utils.Log(ex);
        }
    }
}
