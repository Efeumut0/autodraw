using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using SkiaSharp;

namespace Autodraw;

/// <summary>Creates images with AI, and makes the opened image larger.</summary>
public partial class OpenAIPrompt : Window
{
    private static readonly string[] Qualities = { "low", "medium", "high" };

    private CancellationTokenSource? _running;
    private bool _loading;

    // English in every language of the app, because the services understand it best.
    private const string FirstPrompt =
        "Silhouette vector stencil, anime girl, full body, all black, white background";

    // The two modes need different descriptions.
    private string _newPrompt = FirstPrompt, _extendPrompt = "";

    public OpenAIPrompt()
    {
        InitializeComponent();

        Service.SelectedIndex = Math.Clamp(Utils.ParseNumber(Config.GetEntry("aiService"), 0, 3, 0), 0, 3);
        Prompt.Text = _newPrompt;
        Service.SelectionChanged += (_, _) =>
        {
            if (Service.SelectedIndex < 0) return;
            Config.SetEntry("aiService", Service.SelectedIndex.ToString());
            ShowService();
        };
        Shape.SelectionChanged += (_, _) => ShowService();
        ExtendMode.IsCheckedChanged += (_, _) =>
        {
            // Every mode keeps its own text.
            if (IsExtending) (_newPrompt, Prompt.Text) = (Prompt.Text ?? "", _extendPrompt);
            else (_extendPrompt, Prompt.Text) = (Prompt.Text ?? "", _newPrompt);
            // The free service that can extend images without a key.
            if (IsExtending && !AiImages.CanExtend(Selected)) Service.SelectedIndex = (int)AiService.Horde;
            ShowService();
        };
        foreach (var box in new[] { LeftText, TopText, RightText, BottomText })
        {
            box.TextChanged += (_, _) => ShowMargins();
            NumberWheel.Attach(box, 0, 100, 5);
        }

        // TextChanged comes later, when another service can be selected already.
        Key.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBox.TextProperty && Selected != AiService.Pollinations) SaveKey(KeyEntry, Key.Text);
        };
        Account.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBox.TextProperty) SaveKey("CloudflareAccount", Account.Text);
        };
        GetKey.Click += (_, _) => OpenKeyPage();
        CloseAppButton.Click += (_, _) => Close();
        CancelButton.Click += (_, _) => _running?.Cancel();
        Generate.Click += GenerateOnClick;
        // The image can be changed while this window is open.
        Activated += (_, _) => ShowMargins();
        Closed += (_, _) =>
        {
            _running?.Cancel();
            (OldArea.Source as Bitmap)?.Dispose();
        };
        Loc.Changed += ShowService;
        Closed += (_, _) => Loc.Changed -= ShowService;
        ShowService();
    }

    private bool IsExtending => ExtendMode.IsChecked == true;
    private AiService Selected => (AiService)Math.Max(0, Service.SelectedIndex);

    private string KeyEntry => Selected switch
    {
        AiService.Horde => "HordeKey",
        AiService.Cloudflare => "CloudflareToken",
        _ => "OpenAIKey"
    };

    public void ShowMode(bool extend)
    {
        if (_running is not null) return;
        ExtendMode.IsChecked = extend;
        NewMode.IsChecked = !extend;
        ShowMargins();
    }

    private void SaveKey(string entry, string? value)
    {
        if (_loading) return;
        Config.SetEntry(entry, string.IsNullOrWhiteSpace(value) ? null : value.Trim());
    }

    private void ShowService()
    {
        var service = Selected;
        _loading = true;
        Key.Text = service == AiService.Pollinations ? "" : Config.GetEntry(KeyEntry);
        Account.Text = Config.GetEntry("CloudflareAccount");
        _loading = false;

        KeyPanel.IsVisible = service != AiService.Pollinations;
        Account.IsVisible = service == AiService.Cloudflare;
        Key.Watermark = Loc.Get(service switch
        {
            AiService.Horde => "AIKeyOptional",
            AiService.Cloudflare => "AIToken",
            _ => "AIKeyNeeded"
        });
        Quality.IsVisible = service == AiService.OpenAi;
        NewPanel.IsVisible = !IsExtending;
        ExtendPanel.IsVisible = IsExtending;
        Prompt.Watermark = Loc.Get(IsExtending ? "AIExtendWatermark" : "AINewWatermark");
        ToolTip.SetTip(Prompt, Loc.Get(IsExtending ? "Tip_AIExtendPrompt" : "Tip_AIPrompt"));
        ShowLimits();
        ShowMargins();
        ShowRunning();
    }

    private void ShowLimits()
    {
        var text = Loc.Get("AILimit" + Selected, AiImages.CloudflareLeft(!IsExtending && Shape.SelectedIndex == 0));
        if (IsExtending) text += "\n" + Loc.Get("AIExtend" + Selected);
        Limits.Text = text;
    }

    private void ShowRunning()
    {
        var running = _running is not null;
        foreach (var control in new Control[] { NewMode, ExtendMode, Service, KeyPanel, Prompt, NewPanel, ExtendPanel, Quality }) control.IsEnabled = !running;
        CancelButton.IsVisible = running;
        Generate.IsEnabled = !running && (!IsExtending || AiImages.CanExtend(Selected));
        Generate.Content = Loc.Get(running ? "AIGenerating" : IsExtending ? "AIExtend" : "AIGenerate");
        if (!running) Status.Text = "";
    }

    // Extending

    private static int Percent(TextBox box)
    {
        return Utils.ParseNumber(box.Text, 0, 100, 0);
    }

    private PixelThickness Margins(int width, int height)
    {
        return new PixelThickness(width * Percent(LeftText) / 100, height * Percent(TopText) / 100, width * Percent(RightText) / 100,
            height * Percent(BottomText) / 100);
    }

    /// <summary>Shows the image and the area around it that will be added.</summary>
    private void ShowMargins()
    {
        if (!IsExtending) return;
        using var image = MainWindow.CurrentMainWindow?.CopyImage();
        var old = OldArea.Source as Bitmap;
        OldArea.Source = null;
        old?.Dispose();
        OldArea.IsVisible = NewArea.IsVisible = image is not null;
        NewSize.Text = image is null ? Loc.Get("AINoImage") : "";
        if (image is null) return;

        var margins = Margins(image.Width, image.Height);
        double width = image.Width + margins.Left + margins.Right, height = image.Height + margins.Top + margins.Bottom;
        NewSize.Text = $"{image.Width}x{image.Height} → {width}x{height}";
        var scale = Math.Min((Picture.Width - 8) / width, (Picture.Height - 8) / height);
        double left = (Picture.Width - width * scale) / 2, top = (Picture.Height - height * scale) / 2;
        NewArea.Width = width * scale;
        NewArea.Height = height * scale;
        Canvas.SetLeft(NewArea, left);
        Canvas.SetTop(NewArea, top);
        OldArea.Width = image.Width * scale;
        OldArea.Height = image.Height * scale;
        Canvas.SetLeft(OldArea, left + margins.Left * scale);
        Canvas.SetTop(OldArea, top + margins.Top * scale);

        using var small = image.Resize(new SKSizeI(Math.Max(1, (int)(OldArea.Width * 2)), Math.Max(1, (int)(OldArea.Height * 2))), SKFilterQuality.Medium);
        using var data = small.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = new MemoryStream(data.ToArray());
        OldArea.Source = new Bitmap(stream);
    }

    // Requests

    private async void GenerateOnClick(object? sender, RoutedEventArgs e)
    {
        await Run();
    }

    private string? Problem()
    {
        if (!AiImages.HasKey(Selected)) return Loc.Get(Selected == AiService.Cloudflare ? "AINoCloudflare" : "AINoKeyMessage");
        if (!IsExtending) return string.IsNullOrWhiteSpace(Prompt.Text) ? Loc.Get("AINoPrompt") : null;
        if (MainWindow.CurrentMainWindow?.HasImage != true) return Loc.Get("AINoImage");
        return Percent(LeftText) + Percent(TopText) + Percent(RightText) + Percent(BottomText) == 0 ? Loc.Get("AINoMargins") : null;
    }

    private async Task Run()
    {
        if (_running is not null || MainWindow.CurrentMainWindow is not { } window) return;
        if (Problem() is { } problem)
        {
            new MessageBox().ShowMessageBox(Loc.Get("Error"), problem, "error");
            return;
        }

        var service = Selected;
        var quality = Qualities[Math.Max(0, Quality.SelectedIndex)];
        var prompt = Prompt.Text ?? "";
        using var running = _running = new CancellationTokenSource();
        ShowRunning();
        ShowWait(null);
        try
        {
            if (IsExtending)
            {
                var opened = window.CurrentImage;
                using var image = window.CopyImage()!;
                if (string.IsNullOrWhiteSpace(prompt)) prompt = "continue the background and the scene in the same style";
                var result = await AiImages.Extend(service, image, Margins(image.Width, image.Height), prompt, quality, ShowWait, running.Token);
                // Do not replace another image that was opened while waiting.
                if (window.CurrentImage != opened)
                {
                    result.Dispose();
                    throw new InvalidOperationException(Loc.Get("AIImageChanged"));
                }

                window.ShowExtended(result);
            }
            else
            {
                window.ImportImage(null, await AiImages.Generate(service, prompt, (AiShape)Math.Max(0, Shape.SelectedIndex), quality, ShowWait, running.Token));
            }
        }
        catch (OperationCanceledException) when (running.IsCancellationRequested)
        {
            // The user stopped it.
        }
        catch (Exception ex)
        {
            Utils.Log(ex);
            var message = ex is OperationCanceledException ? Loc.Get("AITooLong") : ex.Message;
            new MessageBox().ShowMessageBox(Loc.Get("Error"), Loc.Get("AIFailed", message), "error");
        }
        finally
        {
            _running = null;
            ShowService();
        }
    }

    private void ShowWait(int? seconds)
    {
        if (_running is null) return;
        Status.Text = seconds is > 0 ? Loc.Get("AIWait", Loc.Duration(seconds.Value * 1000d)) : Loc.Get("AIWorking");
    }

    private void OpenKeyPage()
    {
        var address = Selected switch
        {
            AiService.Horde => "https://aihorde.net/register",
            AiService.Cloudflare => "https://dash.cloudflare.com/?to=/:account/ai/workers-ai",
            _ => "https://platform.openai.com/api-keys"
        };
        try
        {
            Process.Start(new ProcessStartInfo(address) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Utils.Log(ex);
        }
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) return;
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && e.GetPosition(this).Y <= 20)
            BeginMoveDrag(e);
    }
}
