namespace TranscriptionApi.Application;

public interface ITranscribeUseCase
{
    Task<TranscriptionResult> ExecuteAsync(
        Stream audioStream,
        string fileName,
        string? contentType,
        long? declaredLength,
        TranscriptionOptions options,
        CancellationToken cancellationToken);
}
