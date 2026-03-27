using TranscriptionApi.Application;

namespace TranscriptionApi.Infrastructure;

public sealed class LocalTranscriptionBackendStub : ITranscriptionBackend
{
    public Task<TranscriptionResult> TranscribeAsync(
        Stream audioStream,
        string fileName,
        string? contentType,
        TranscriptionOptions options,
        CancellationToken cancellationToken) =>
        Task.FromException<TranscriptionResult>(new LocalTranscriptionNotAvailableException());
}
