using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SkiaSharp;

namespace Autodraw;

public enum AiService
{
    Pollinations,
    Horde,
    Cloudflare,
    OpenAi
}

public enum AiShape
{
    Square,
    Landscape,
    Portrait
}

/// <summary>Requests images from the services that the user can choose.</summary>
public static class AiImages
{
    // OpenAI shut down DALL-E 2 and 3 on 12 May 2026, and names this model as the replacement.
    private const string OpenAiModel = "gpt-image-2";
    private const string FastFlux = "@cf/black-forest-labs/flux-1-schnell", EditFlux = "@cf/black-forest-labs/flux-2-klein-4b";

    // What Cloudflare gives away every day, and what one image takes from it.
    private const double DailyNeurons = 10_000, FastFluxNeurons = 4 * 4.8 + 4 * 9.6, EditFluxNeurons = 104.2;

    private const string AnonymousHordeKey = "0000000000";
    // Larger images are only for users who earned points by helping others.
    private const int HordeArea = 576 * 576;
    private static readonly TimeSpan LongestWait = TimeSpan.FromMinutes(40);

    private static HttpClient _client = NewClient(new HttpClientHandler());

    /// <summary>Milliseconds between two questions whether the image is ready. Shorter in tests.</summary>
    public static int PollEvery = 5000;

    private static HttpClient NewClient(HttpMessageHandler handler)
    {
        var client = new HttpClient(handler) { Timeout = TimeSpan.FromMinutes(5), MaxResponseContentBufferSize = 60 << 20 };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("AutoDraw/2.3");
        return client;
    }

    /// <summary>Replaces the internet in tests.</summary>
    public static void UseHandler(HttpMessageHandler handler)
    {
        _client = NewClient(handler);
    }

    public static bool CanExtend(AiService service)
    {
        return service != AiService.Pollinations;
    }

    public static bool HasKey(AiService service)
    {
        return service switch
        {
            AiService.Cloudflare => Entry("CloudflareAccount") is not null && Entry("CloudflareToken") is not null,
            AiService.OpenAi => Entry("OpenAIKey") is not null,
            _ => true
        };
    }

    private static string? Entry(string name)
    {
        var value = Config.GetEntry(name)?.Trim();
        return string.IsNullOrEmpty(value) ? null : value;
    }

    // New images

    /// <param name="quality">low, medium or high. Only OpenAI has this choice.</param>
    /// <param name="status">Gets the seconds that are left, or null if the service does not say it.</param>
    public static Task<byte[]> Generate(AiService service, string prompt, AiShape shape, string quality, Action<int?> status, CancellationToken cancel)
    {
        return service switch
        {
            AiService.Pollinations => AskPollinations(prompt, shape, status, cancel),
            AiService.Horde => AskHorde(prompt, shape switch
            {
                AiShape.Landscape => new PixelSize(640, 512),
                AiShape.Portrait => new PixelSize(512, 640),
                _ => new PixelSize(512, 512)
            }, null, null, status, cancel),
            // The fast model only makes square images.
            AiService.Cloudflare when shape == AiShape.Square => AskCloudflare(FastFlux, FastFluxNeurons,
                Json(new { prompt = Shorten(prompt, 2048), steps = 4 }), cancel),
            AiService.Cloudflare => AskCloudflare(EditFlux, EditFluxNeurons,
                FluxForm(prompt, shape == AiShape.Landscape ? new PixelSize(1024, 768) : new PixelSize(768, 1024), null), cancel),
            _ => AskOpenAi("generations", Json(new
            {
                model = OpenAiModel, prompt, quality, n = 1,
                size = shape switch { AiShape.Landscape => "1536x1024", AiShape.Portrait => "1024x1536", _ => "1024x1024" }
            }), cancel)
        };
    }

    private static async Task<byte[]> AskPollinations(string prompt, AiShape shape, Action<int?> status, CancellationToken cancel)
    {
        var (width, height) = shape switch { AiShape.Landscape => (768, 512), AiShape.Portrait => (512, 768), _ => (768, 768) };
        for (var attempt = 0;; attempt++)
        {
            // The same address gives the same image again, so the seed has to change.
            var address = $"https://image.pollinations.ai/prompt/{Uri.EscapeDataString(Shorten(prompt, 1200))}" +
                          $"?width={width}&height={height}&seed={Random.Shared.Next(1, int.MaxValue)}";
            using var response = await _client.GetAsync(address, cancel);
            if (response.IsSuccessStatusCode && response.Content.Headers.ContentType?.MediaType?.StartsWith("image/") == true)
                return await response.Content.ReadAsByteArrayAsync(cancel);

            var text = await response.Content.ReadAsStringAsync(cancel);
            // One image every 45 seconds is free. The answer says how long to wait.
            if (response.StatusCode is HttpStatusCode.PaymentRequired or HttpStatusCode.TooManyRequests && attempt < 3 &&
                Regex.Match(text, @"Retry after (\d{1,3})\s*s") is { Success: true } wait)
            {
                for (var left = int.Parse(wait.Groups[1].Value, CultureInfo.InvariantCulture) + 1; left > 0; left--)
                {
                    status(left);
                    await Task.Delay(Math.Min(1000, PollEvery), cancel);
                }

                status(null);
                continue;
            }

            throw Failure(response, text);
        }
    }

    // AI Horde: volunteers calculate the images, so there is a queue.

    private static async Task<byte[]> AskHorde(string prompt, PixelSize size, SKBitmap? image, SKBitmap? mask, Action<int?> status, CancellationToken cancel)
    {
        var body = new JObject
        {
            ["prompt"] = Shorten(prompt, 1500) + " ### text, watermark, frame, border, blurry",
            ["nsfw"] = false,
            ["censor_nsfw"] = true,
            ["r2"] = true,
            ["params"] = new JObject { ["width"] = size.Width, ["height"] = size.Height, ["steps"] = 25, ["n"] = 1, ["cfg_scale"] = 7 }
        };
        if (image is not null && mask is not null)
        {
            body["source_image"] = Convert.ToBase64String(Encode(image, SKEncodedImageFormat.Webp));
            body["source_mask"] = Convert.ToBase64String(Encode(mask, SKEncodedImageFormat.Webp));
            body["source_processing"] = "inpainting";
            body["params"]!["denoising_strength"] = 1;
            // Made for filling in missing parts.
            body["models"] = new JArray("Deliberate Inpainting", "DreamShaper Inpainting", "Realistic Vision Inpainting",
                "Anything Diffusion Inpainting", "stable_diffusion_inpainting");
        }

        var started = await Horde(HttpMethod.Post, "async", body, cancel);
        var id = (string?)started["id"] ?? throw new HttpRequestException("No image in the answer.");
        try
        {
            var until = DateTime.UtcNow + LongestWait;
            while (true)
            {
                await Task.Delay(PollEvery, cancel);
                JObject state;
                try
                {
                    state = await Horde(HttpMethod.Get, "check/" + id, null, cancel);
                }
                catch (HttpRequestException ex) when (ex.StatusCode is null or HttpStatusCode.TooManyRequests or >= HttpStatusCode.InternalServerError)
                {
                    // One failed question does not mean that the image is lost.
                    if (DateTime.UtcNow > until) throw;
                    continue;
                }

                if ((bool?)state["done"] == true) break;
                if ((bool?)state["faulted"] == true || (bool?)state["is_possible"] == false) throw new HttpRequestException(Loc.Get("AINobodyFree"));
                if (DateTime.UtcNow > until) throw new TimeoutException(Loc.Get("AITooLong"));
                status((int?)state["wait_time"]);
            }

            status(null);
            var result = (await Horde(HttpMethod.Get, "status/" + id, null, cancel))["generations"]?.FirstOrDefault();
            if ((bool?)result?["censored"] == true) throw new HttpRequestException(Loc.Get("AICensored"));
            var data = (string?)result?["img"] ?? throw new HttpRequestException("No image in the answer.");
            return data.StartsWith("http") ? await _client.GetByteArrayAsync(data, cancel) : Convert.FromBase64String(data);
        }
        catch (OperationCanceledException)
        {
            // Frees the place in the queue for others.
            try
            {
                await Horde(HttpMethod.Delete, "status/" + id, null, CancellationToken.None);
            }
            catch (Exception ex)
            {
                Utils.Log(ex);
            }

            throw;
        }
    }

    private static async Task<JObject> Horde(HttpMethod method, string path, JObject? body, CancellationToken cancel)
    {
        using var request = new HttpRequestMessage(method, "https://aihorde.net/api/v2/generate/" + path);
        request.Headers.Add("apikey", Entry("HordeKey") ?? AnonymousHordeKey);
        request.Headers.Add("Client-Agent", "AutoDraw:2.3:unknown");
        if (body is not null) request.Content = new StringContent(body.ToString(Formatting.None), Encoding.UTF8, "application/json");
        return await Send(request, cancel);
    }

    // Cloudflare

    private static HttpContent FluxForm(string prompt, PixelSize size, SKBitmap? image)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(Shorten(prompt, 2048)), "prompt" },
            { new StringContent(size.Width.ToString()), "width" },
            { new StringContent(size.Height.ToString()), "height" }
        };
        if (image is null) return form;
        var file = new ByteArrayContent(Encode(image, SKEncodedImageFormat.Png));
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "input_image_0", "image.png");
        return form;
    }

    private static async Task<byte[]> AskCloudflare(string model, double neurons, HttpContent content, CancellationToken cancel)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"https://api.cloudflare.com/client/v4/accounts/{Uri.EscapeDataString(Entry("CloudflareAccount") ?? "")}/ai/run/{model}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Entry("CloudflareToken"));
        request.Content = content;
        var json = await Send(request, cancel);
        var data = (string?)json["result"]?["image"] ?? throw new HttpRequestException("No image in the answer.");
        Config.SetEntry("cloudflareUsed", $"{Today} {(UsedNeurons + neurons).ToString(CultureInfo.InvariantCulture)}");
        return Convert.FromBase64String(data);
    }

    // The free amount starts again at midnight UTC.
    private static string Today => DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static double UsedNeurons
    {
        get
        {
            var parts = Config.GetEntry("cloudflareUsed")?.Split(' ');
            return parts is { Length: 2 } && parts[0] == Today && double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var used)
                ? used
                : 0;
        }
    }

    /// <summary>About how many more images Cloudflare gives away today. Only knows the images that this program made.</summary>
    public static int CloudflareLeft(bool square)
    {
        return Math.Max(0, (int)((DailyNeurons - UsedNeurons) / (square ? FastFluxNeurons : EditFluxNeurons)));
    }

    // OpenAI

    private static async Task<byte[]> AskOpenAi(string action, HttpContent content, CancellationToken cancel)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/images/" + action);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Entry("OpenAIKey"));
        request.Content = content;
        var json = await Send(request, cancel);
        return Convert.FromBase64String((string?)json["data"]?[0]?["b64_json"] ?? throw new HttpRequestException("No image in the answer."));
    }

    // Making an image larger

    /// <summary>Lets the service continue the image outside its edges. The image itself is not changed.</summary>
    /// <param name="margins">How many pixels are added at each side.</param>
    public static async Task<SKBitmap> Extend(AiService service, SKBitmap image, PixelThickness margins, string prompt, string quality,
        Action<int?> status, CancellationToken cancel)
    {
        var target = new PixelSize(image.Width + margins.Left + margins.Right, image.Height + margins.Top + margins.Bottom);
        var work = WorkSize(service, target);
        double scaleX = (double)work.Width / target.Width, scaleY = (double)work.Height / target.Height;
        // The part of the working image that is known already.
        var known = SKRectI.Round(new SKRect((float)(margins.Left * scaleX), (float)(margins.Top * scaleY),
            (float)((margins.Left + image.Width) * scaleX), (float)((margins.Top + image.Height) * scaleY)));

        using var padded = await Task.Run(() => Pad(image, work, known), cancel);
        byte[] answer;
        switch (service)
        {
            case AiService.Horde:
            {
                using var mask = Mask(work, known, margins, SKColors.White, SKColors.Black);
                answer = await AskHorde(prompt, work, padded, mask, status, cancel);
                break;
            }
            case AiService.Cloudflare:
            {
                // Images that are sent must be smaller than 512 pixels. There is no mask, so the text has to explain it.
                var shrink = Math.Min(1, 511d / Math.Max(work.Width, work.Height));
                using var small = padded.Resize(new SKSizeI(Math.Max(1, (int)(work.Width * shrink)), Math.Max(1, (int)(work.Height * shrink))),
                    SKFilterQuality.High);
                answer = await AskCloudflare(EditFlux, EditFluxNeurons + 21.48, FluxForm(
                    "Keep the picture in the middle exactly the same, at the same place and size. Replace the smeared borders around it with a natural continuation of the scene: " +
                    prompt, work, small), cancel);
                break;
            }
            case AiService.OpenAi:
            {
                using var mask = Mask(work, known, margins, SKColors.Transparent, SKColors.Black);
                using var form = new MultipartFormDataContent
                {
                    { new StringContent(OpenAiModel), "model" },
                    { new StringContent("Continue the picture naturally outside its edges and keep the existing part unchanged. In the new area: " + prompt), "prompt" },
                    { new StringContent($"{work.Width}x{work.Height}"), "size" },
                    { new StringContent(quality), "quality" },
                    { Png(padded), "image", "image.png" },
                    { Png(mask), "mask", "mask.png" }
                };
                answer = await AskOpenAi("edits", form, cancel);
                break;
            }
            default:
                throw new NotSupportedException();
        }

        return await Task.Run(() =>
        {
            using var result = ImageTools.Decode(answer) ?? throw new HttpRequestException(Loc.Get("ErrorBadImage"));
            return Combine(result, image, target, margins);
        }, cancel);
    }

    /// <summary>The size in which the service draws. It has about the same shape as the finished image.</summary>
    public static PixelSize WorkSize(AiService service, PixelSize target)
    {
        var (step, longest, smallest) = service switch
        {
            AiService.Horde => (64, 768, 256),
            AiService.Cloudflare => (16, 1024, 256),
            _ => (16, 1536, 512)
        };
        var scale = (double)longest / Math.Max(target.Width, target.Height);

        int Round(int length)
        {
            return Math.Clamp((int)Math.Round(length * scale / step) * step, smallest, longest);
        }

        var size = new PixelSize(Round(target.Width), Round(target.Height));
        while (service == AiService.Horde && size.Width * size.Height > HordeArea)
        {
            scale *= 0.97;
            size = new PixelSize(Round(target.Width), Round(target.Height));
        }

        return size;
    }

    /// <summary>Puts the image in its place and pulls its outermost pixels outwards, which shows the service the right colours.</summary>
    private static SKBitmap Pad(SKBitmap image, PixelSize size, SKRectI known)
    {
        using var flat = new SKBitmap(image.Info);
        using (var canvas = new SKCanvas(flat))
        {
            // Transparent parts would be black otherwise.
            canvas.Clear(SKColors.White);
            canvas.DrawBitmap(image, 0, 0);
        }

        using var scaled = flat.Resize(new SKSizeI(Math.Max(1, known.Width), Math.Max(1, known.Height)), SKFilterQuality.High);
        var from = EditLayer.Pixels(scaled);
        var result = new SKBitmap(size.Width, size.Height);
        var to = EditLayer.Pixels(result);
        for (var y = 0; y < size.Height; y++)
        for (var x = 0; x < size.Width; x++)
            to[y * size.Width + x] = 0xFF000000 | from[Math.Clamp(y - known.Top, 0, scaled.Height - 1) * scaled.Width + Math.Clamp(x - known.Left, 0, scaled.Width - 1)];
        return result;
    }

    /// <summary>Marks what the service has to draw. Reaches a bit into the image, so that both parts fit together.</summary>
    private static SKBitmap Mask(PixelSize size, SKRectI known, PixelThickness margins, SKColor draw, SKColor keep)
    {
        const int overlap = 6;
        var mask = new SKBitmap(size.Width, size.Height);
        mask.Erase(draw);
        var inner = new SKRectI(known.Left + (margins.Left > 0 ? overlap : 0), known.Top + (margins.Top > 0 ? overlap : 0),
            known.Right - (margins.Right > 0 ? overlap : 0), known.Bottom - (margins.Bottom > 0 ? overlap : 0));
        mask.Erase(keep, inner);
        return mask;
    }

    /// <summary>Lays the opened image over the answer, with soft edges, because services also change what they should keep.</summary>
    private static SKBitmap Combine(SKBitmap answer, SKBitmap image, PixelSize target, PixelThickness margins)
    {
        var result = answer.Width == target.Width && answer.Height == target.Height
            ? answer.Copy()
            : answer.Resize(new SKSizeI(target.Width, target.Height), SKFilterQuality.High);
        var soft = Math.Clamp(Math.Min(image.Width, image.Height) / 50, 1, 12);
        var from = EditLayer.Pixels(image);
        var to = EditLayer.Pixels(result);
        for (var y = 0; y < image.Height; y++)
        for (var x = 0; x < image.Width; x++)
        {
            var edge = soft;
            if (margins.Left > 0) edge = Math.Min(edge, x + 1);
            if (margins.Top > 0) edge = Math.Min(edge, y + 1);
            if (margins.Right > 0) edge = Math.Min(edge, image.Width - x);
            if (margins.Bottom > 0) edge = Math.Min(edge, image.Height - y);
            var share = edge / (double)soft;

            var i = (y + margins.Top) * target.Width + x + margins.Left;
            uint top = from[y * image.Width + x], below = to[i], mixed = 0xFF000000;
            // The colours of a transparent pixel are stored darker already.
            var clear = 1 - (top >> 24) / 255d;
            for (var shift = 0; shift <= 16; shift += 8)
            {
                var color = ((top >> shift) & 0xFF) + clear * 255;
                mixed |= (uint)Math.Clamp(Math.Round(color * share + ((below >> shift) & 0xFF) * (1 - share)), 0, 255) << shift;
            }

            to[i] = mixed;
        }

        return result;
    }

    // Requests

    private static StringContent Json(object body)
    {
        return new StringContent(JsonConvert.SerializeObject(body), Encoding.UTF8, "application/json");
    }

    private static byte[] Encode(SKBitmap image, SKEncodedImageFormat format)
    {
        using var data = image.Encode(format, 100);
        return data.ToArray();
    }

    private static ByteArrayContent Png(SKBitmap image)
    {
        var content = new ByteArrayContent(Encode(image, SKEncodedImageFormat.Png));
        content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        return content;
    }

    private static string Shorten(string text, int length)
    {
        text = text.Trim();
        return text.Length <= length ? text : text[..length];
    }

    private static async Task<JObject> Send(HttpRequestMessage request, CancellationToken cancel)
    {
        using var response = await _client.SendAsync(request, cancel);
        var text = await response.Content.ReadAsStringAsync(cancel);
        if (!response.IsSuccessStatusCode) throw Failure(response, text);
        try
        {
            return JObject.Parse(text);
        }
        catch (JsonException)
        {
            throw new HttpRequestException("The answer could not be read.");
        }
    }

    /// <summary>Finds the explanation in the answer. Every service writes it in another place.</summary>
    private static HttpRequestException Failure(HttpResponseMessage response, string text)
    {
        string? message = null;
        try
        {
            var json = JObject.Parse(text);
            message = (string?)json.SelectToken("error.message") ?? (string?)json.SelectToken("errors[0].message") ??
                      (json["message"] is JValue value ? (string?)value : null);
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or InvalidCastException)
        {
            // Not every answer is JSON.
        }

        return new HttpRequestException(string.IsNullOrWhiteSpace(message) ? $"HTTP {(int)response.StatusCode}" : Shorten(message, 400), null,
            response.StatusCode);
    }
}

/// <summary>Whole pixels at the four sides of an image.</summary>
public record struct PixelThickness(int Left, int Top, int Right, int Bottom);
