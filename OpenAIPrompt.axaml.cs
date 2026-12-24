using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Autodraw;

public partial class OpenAIPrompt : Window
{
    // OpenAI shut down DALL-E 2 and 3 on 12 May 2026, and names this model as the replacement.
    private const string ImageModel = "gpt-image-2";
    private static readonly string[] Qualities = { "low", "medium", "high" };

    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromMinutes(5) };

    public OpenAIPrompt()
    {
        InitializeComponent();

        var hasKey = !string.IsNullOrWhiteSpace(Config.GetEntry("OpenAIKey"));
        Warning1.IsVisible = !hasKey;
        Warning2.IsVisible = !hasKey;

        Prompt.Text = Loc.Get("AIPrompt");
        foreach (var size in new[] { "1024x1024", "1024x1536", "1536x1024" }) Resolution.Items.Add(size);
        Resolution.SelectedIndex = 0;

        CloseAppButton.Click += (_, _) => Close();
        Generate.Click += GenerateOnClick;
    }

    private async void GenerateOnClick(object? sender, RoutedEventArgs e)
    {
        var key = Config.GetEntry("OpenAIKey");
        if (string.IsNullOrWhiteSpace(key))
        {
            new MessageBox().ShowMessageBox(Loc.Get("Error"), Loc.Get("AINoKeyMessage"), "error");
            return;
        }

        Generate.IsEnabled = false;
        GenerateText.Text = Loc.Get("AIGenerating");
        try
        {
            var image = await RequestImage(key.Trim(), Prompt.Text ?? "", (string)Resolution.SelectedItem!,
                Qualities[Math.Max(0, Quality.SelectedIndex)]);
            MainWindow.CurrentMainWindow?.ImportImage(null, image);
        }
        catch (Exception ex)
        {
            Utils.Log(ex);
            new MessageBox().ShowMessageBox(Loc.Get("Error"), Loc.Get("AIFailed", ex.Message), "error");
        }
        finally
        {
            Generate.IsEnabled = true;
            GenerateText.Text = Loc.Get("AIGenerate");
        }
    }

    private static async Task<byte[]> RequestImage(string key, string prompt, string size, string quality)
    {
        var body = JsonConvert.SerializeObject(new { model = ImageModel, prompt, size, quality, n = 1 });
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/images/generations");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        request.Content = new StringContent(body, Encoding.UTF8, "application/json");

        using var response = await Client.SendAsync(request);
        var json = JObject.Parse(await response.Content.ReadAsStringAsync());
        if (json["error"] is JObject error) throw new HttpRequestException((string?)error["message"]);
        response.EnsureSuccessStatusCode();

        var encoded = (string?)json["data"]?[0]?["b64_json"] ?? throw new HttpRequestException("No image in the answer.");
        return Convert.FromBase64String(encoded);
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) return;
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && e.GetPosition(this).Y <= 20)
            BeginMoveDrag(e);
    }
}
