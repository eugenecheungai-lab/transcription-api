namespace TranscriptionApi.Application;

/// <summary>Provider-specific transcription (OpenAI, local Whisper, etc.).</summary>
public interface ITranscriptionBackend
{
    Task<TranscriptionResult> TranscribeAsync(
        Stream audioStream,
        string fileName,
        string? contentType,
        TranscriptionOptions options,
        CancellationToken cancellationToken);
}
