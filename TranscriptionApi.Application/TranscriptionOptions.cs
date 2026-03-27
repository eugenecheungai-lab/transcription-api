namespace TranscriptionApi.Application;

public sealed class TranscriptionOptions
{
    public string Model { get; init; } = "whisper-1";

    public string? Language { get; init; }

    public TranscriptionResponseFormat ResponseFormat { get; init; } = TranscriptionResponseFormat.Json;

    public TranscriptionBackend Backend { get; init; } = TranscriptionBackend.Auto;

    /// <summary>Optional per-request key (e.g. from X-OpenAI-Api-Key). Overrides configured <c>OpenAi:ApiKey</c> when set.</summary>
    public string? OpenAiApiKey { get; init; }
}
