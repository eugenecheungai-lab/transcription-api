using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TranscriptionApi.Application;
using TranscriptionApi.Infrastructure;
using Xunit;

namespace TranscriptionApi.Tests;

public sealed class OpenAiTranscriptionBackendTests
{
    [Fact]
    public async Task Parses_json_response()
    {
        var handler = new StubMessageHandler(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"text":"  hello world  "}""", Encoding.UTF8, "application/json"),
            });

        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.openai.com/v1/") };
        var backend = new OpenAiTranscriptionBackend(
            http,
            Options.Create(new OpenAiOptions { ApiKey = "sk-test" }),
            NullLogger<OpenAiTranscriptionBackend>.Instance);

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes("unused"));
        var result = await backend.TranscribeAsync(stream, "clip.mp3", "audio/mpeg", new TranscriptionOptions(), CancellationToken.None);

        Assert.Equal("hello world", result.Text);
    }

    [Fact]
    public async Task Maps_unauthorized_to_provider_exception()
    {
        var handler = new StubMessageHandler(
            new HttpResponseMessage(HttpStatusCode.Unauthorized)
            {
                Content = new StringContent("""{"error":{"message":"bad key"}}""", Encoding.UTF8, "application/json"),
            });

        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.openai.com/v1/") };
        var backend = new OpenAiTranscriptionBackend(
            http,
            Options.Create(new OpenAiOptions { ApiKey = "sk-test" }),
            NullLogger<OpenAiTranscriptionBackend>.Instance);

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes("unused"));

        await Assert.ThrowsAsync<TranscriptionProviderException>(() =>
            backend.TranscribeAsync(stream, "clip.mp3", "audio/mpeg", new TranscriptionOptions(), CancellationToken.None));
    }

    private sealed class StubMessageHandler : HttpMessageHandler
    {
        private readonly HttpResponseMessage _response;

        public StubMessageHandler(HttpResponseMessage response)
        {
            _response = response;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(_response);
        }
    }
}
