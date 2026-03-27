using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TranscriptionApi.Application;

namespace TranscriptionApi.Infrastructure;

public sealed class OpenAiTranscriptionBackend : ITranscriptionBackend
{
    private readonly HttpClient _httpClient;
    private readonly OpenAiOptions _options;
    private readonly ILogger<OpenAiTranscriptionBackend> _logger;

    public OpenAiTranscriptionBackend(HttpClient httpClient, IOptions<OpenAiOptions> options, ILogger<OpenAiTranscriptionBackend> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<TranscriptionResult> TranscribeAsync(
        Stream audioStream,
        string fileName,
        string? contentType,
        TranscriptionOptions options,
        CancellationToken cancellationToken)
    {
        var apiKey = !string.IsNullOrWhiteSpace(options.OpenAiApiKey) ? options.OpenAiApiKey : _options.ApiKey;
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new TranscriptionProviderException(
                "OpenAI API key is not configured. Set OpenAi:ApiKey or OPENAI_API_KEY on the API, or send header X-OpenAI-Api-Key from the client (e.g. the desktop app).");

        using var form = new MultipartFormDataContent();

        var streamForUpload = new NonDisposingStream(audioStream);
        var fileContent = new StreamContent(streamForUpload);
        if (!string.IsNullOrWhiteSpace(contentType))
        {
            fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        }

        form.Add(fileContent, "file", Path.GetFileName(fileName));
        form.Add(new StringContent(options.Model), "model");
        form.Add(new StringContent(MapResponseFormat(options.ResponseFormat)), "response_format");

        if (!string.IsNullOrWhiteSpace(options.Language))
            form.Add(new StringContent(options.Language), "language");

        using var request = new HttpRequestMessage(HttpMethod.Post, "audio/transcriptions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Content = form;

        using var response = await SendAsyncOrThrow().ConfigureAwait(false);

        if (response.StatusCode == HttpStatusCode.OK)
        {
            return options.ResponseFormat switch
            {
                TranscriptionResponseFormat.Text => await ParseTextResponse(response.Content, cancellationToken)
                    .ConfigureAwait(false),
                _ => await ParseJsonResponse(response.Content, options.ResponseFormat == TranscriptionResponseFormat.VerboseJson, cancellationToken)
                    .ConfigureAwait(false),
            };
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        _logger.LogWarning("OpenAI transcription failed with {Status}: {Body}", (int)response.StatusCode, body);

        var message = response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Transcription provider rejected the API key.",
            HttpStatusCode.TooManyRequests => "Transcription rate limit exceeded. Try again later.",
            _ => "Transcription provider returned an error.",
        };

        throw new TranscriptionProviderException(message);

        async Task<HttpResponseMessage> SendAsyncOrThrow()
        {
            try
            {
                return await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TranscriptionProviderException("Transcription request timed out.");
            }
            catch (Exception ex)
            {
                throw new TranscriptionProviderException("Transcription request failed.", ex);
            }
        }
    }

    private static async Task<TranscriptionResult> ParseTextResponse(HttpContent content, CancellationToken cancellationToken)
    {
        var text = await content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        return new TranscriptionResult { Text = text.Trim() };
    }

    private static async Task<TranscriptionResult> ParseJsonResponse(HttpContent content, bool includeSegments, CancellationToken cancellationToken)
    {
        await using var stream = await content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);

        var root = doc.RootElement;
        var text = (root.GetProperty("text").GetString() ?? "").Trim();
        string? language = null;
        if (root.TryGetProperty("language", out var langEl))
            language = langEl.GetString();

        IReadOnlyList<TranscriptionSegment>? segments = null;
        if (includeSegments && root.TryGetProperty("segments", out var segEl) && segEl.ValueKind == JsonValueKind.Array)
        {
            var list = new List<TranscriptionSegment>();
            var id = 0;
            foreach (var item in segEl.EnumerateArray())
            {
                if (item.TryGetProperty("start", out var startEl) && item.TryGetProperty("end", out var endEl) && item.TryGetProperty("text", out var tEl))
                {
                    list.Add(new TranscriptionSegment
                    {
                        Id = item.TryGetProperty("id", out var idEl) && idEl.TryGetInt32(out var i) ? i : id,
                        Start = startEl.GetDouble(),
                        End = endEl.GetDouble(),
                        Text = tEl.GetString() ?? "",
                    });
                }

                id++;
            }

            segments = list;
        }

        return new TranscriptionResult
        {
            Text = text,
            Language = language,
            Segments = segments,
        };
    }

    private static string MapResponseFormat(TranscriptionResponseFormat format) =>
        format switch
        {
            TranscriptionResponseFormat.VerboseJson => "verbose_json",
            TranscriptionResponseFormat.Text => "text",
            _ => "json",
        };
}
