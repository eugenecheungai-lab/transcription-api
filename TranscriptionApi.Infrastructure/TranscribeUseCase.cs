using Microsoft.Extensions.Logging;
using TranscriptionApi.Application;

namespace TranscriptionApi.Infrastructure;

public sealed class TranscribeUseCase : ITranscribeUseCase
{
    private readonly IAudioFormatValidator _validator;
    private readonly IAudioNormalizer _normalizer;
    private readonly OpenAiTranscriptionBackend _cloud;
    private readonly LocalTranscriptionBackendStub _local;
    private readonly ILogger<TranscribeUseCase> _logger;

    public TranscribeUseCase(
        IAudioFormatValidator validator,
        IAudioNormalizer normalizer,
        OpenAiTranscriptionBackend cloud,
        LocalTranscriptionBackendStub local,
        ILogger<TranscribeUseCase> logger)
    {
        _validator = validator;
        _normalizer = normalizer;
        _cloud = cloud;
        _local = local;
        _logger = logger;
    }

    public async Task<TranscriptionResult> ExecuteAsync(
        Stream audioStream,
        string fileName,
        string? contentType,
        long? declaredLength,
        TranscriptionOptions options,
        CancellationToken cancellationToken)
    {
        var validationError = _validator.Validate(fileName, contentType, declaredLength);
        if (validationError is not null)
            throw new InvalidAudioException(validationError);

        var ext = Path.GetExtension(Path.GetFileName(fileName)).ToLowerInvariant();
        if (string.IsNullOrEmpty(ext))
            throw new InvalidAudioException("File must have an audio extension.");

        var backend = ResolveBackend(options.Backend);

        if (_normalizer.RequiresNormalization(ext))
        {
            _logger.LogInformation("Normalizing audio ({Ext}) before transcription", ext);
            await using var normalized = await _normalizer.NormalizeToMp3Async(audioStream, ext, cancellationToken).ConfigureAwait(false);
            if (normalized.Stream.CanSeek)
                normalized.Stream.Position = 0;

            return await backend.TranscribeAsync(normalized.Stream, normalized.FileName, normalized.ContentType, options, cancellationToken)
                .ConfigureAwait(false);
        }

        if (audioStream.CanSeek)
            audioStream.Position = 0;

        return await backend.TranscribeAsync(audioStream, fileName, contentType, options, cancellationToken).ConfigureAwait(false);
    }

    private ITranscriptionBackend ResolveBackend(TranscriptionBackend backend) =>
        backend switch
        {
            TranscriptionBackend.Local => _local,
            TranscriptionBackend.Cloud => _cloud,
            TranscriptionBackend.Auto => _cloud,
            _ => _cloud,
        };
}
