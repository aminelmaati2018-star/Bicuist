using System.Net.Http.Json;
using System.Text.Json;
using CleanupTool.Configuration;
using Microsoft.Extensions.Options;
using QRCoder;

namespace CleanupTool.Activation;

/// <summary>HTTP client for the Bicuist activation server.</summary>
public sealed class ActivationService : IActivationService
{
    public const string HttpClientName = "activation";

    private static readonly JsonSerializerOptions JsonOpts =
        new() { PropertyNameCaseInsensitive = true };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ActivationOptions _options;

    public ActivationService(IHttpClientFactory httpClientFactory, IOptions<ActivationOptions> options)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
    }

    public async Task<SessionStartResponse?> StartSessionAsync(string pcId, CancellationToken cancellationToken = default)
    {
        try
        {
            var http = _httpClientFactory.CreateClient(HttpClientName);
            var resp = await http.PostAsJsonAsync(
                $"{_options.ServerBase.TrimEnd('/')}/session/start",
                new { pcId },
                cancellationToken);
            resp.EnsureSuccessStatusCode();
            return await resp.Content.ReadFromJsonAsync<SessionStartResponse>(JsonOpts, cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    public async Task ListenForActivationAsync(
        string sessionId,
        Action<SessionStatusResponse> onStatus,
        CancellationToken cancellationToken)
    {
        var url = $"{_options.ServerBase.TrimEnd('/')}/session/events" +
                  $"?sessionId={Uri.EscapeDataString(sessionId)}";

        var http = _httpClientFactory.CreateClient(HttpClientName);
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Accept.ParseAdd("text/event-stream");

        using var resp = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException($"Activation server returned HTTP {(int)resp.StatusCode}.");

        var mediaType = resp.Content.Headers.ContentType?.MediaType ?? "";
        if (!mediaType.Contains("text/event-stream", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Activation server did not open a live status stream.");

        using var stream = await resp.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);

        while (!cancellationToken.IsCancellationRequested && !reader.EndOfStream)
        {
            var line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
            if (line == null) break;

            if (!line.StartsWith("data:", StringComparison.Ordinal)) continue;

            var json = line[5..].Trim();
            if (string.IsNullOrEmpty(json)) continue;

            SessionStatusResponse? evt;
            try { evt = JsonSerializer.Deserialize<SessionStatusResponse>(json, JsonOpts); }
            catch { continue; }

            if (evt == null) continue;

            onStatus(evt);

            if (string.Equals(evt.Status, "confirmed", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrEmpty(evt.LicenseToken)
                && !string.IsNullOrEmpty(evt.Signature))
                break;
        }
    }

    public async Task<SessionStatusResponse?> GetSessionStatusAsync(
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var http = _httpClientFactory.CreateClient(HttpClientName);
            var url = $"{_options.ServerBase.TrimEnd('/')}/api/session/{Uri.EscapeDataString(sessionId)}/status";
            return await http.GetFromJsonAsync<SessionStatusResponse>(url, JsonOpts, cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    public Bitmap GenerateQrCode(string url, int pixelsPerModule = 6)
    {
        using var gen = new QRCodeGenerator();
        using var data = gen.CreateQrCode(url, QRCodeGenerator.ECCLevel.M);
        var pngQr = new PngByteQRCode(data);
        var bytes = pngQr.GetGraphic(pixelsPerModule);

        using var ms = new MemoryStream(bytes);
        using var tmp = Image.FromStream(ms, useEmbeddedColorManagement: false, validateImageData: false);
        return new Bitmap(tmp);
    }
}
