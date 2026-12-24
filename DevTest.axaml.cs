using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using SkiaSharp;

namespace Autodraw;

public partial class DevTest : Window
{
    public DevTest()
    {
        InitializeComponent();
        TestBenchmarking.Click += Benchmark;
        TestPopup.Click += (_, _) => new MessageBox().ShowMessageBox(Loc.Get("MessageWindow"), Loc.Get("DevPopupText"));
    }

    private async void Benchmark(object? sender, RoutedEventArgs e)
    {
        TestBenchmarking.IsEnabled = false;
        BenchmarkResults.Text = Loc.Get("DevResults");
        foreach (var size in new[] { 64, 384, 1024, 3072 })
        {
            var time = await Task.Run(() =>
            {
                using SKBitmap bitmap = new(size, size);
                var clock = Stopwatch.StartNew();
                ImageProcessing.Process(bitmap, new ImageProcessing.Filters { Invert = true }).Dispose();
                return clock.ElapsedMilliseconds;
            });
            BenchmarkResults.Text += $"\n{size}x{size}: {time} ms";
        }

        TestBenchmarking.IsEnabled = true;
    }
}
