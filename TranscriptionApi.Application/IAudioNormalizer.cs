namespace TranscriptionApi.Application;

public interface IAudioNormalizer
{
    bool RequiresNormalization(string extension);

    /// <summary>Produces MP3 suitable for Whisper APIs.</summary>
    Task<NormalizedAudio> NormalizeToMp3Async(Stream source, string sourceExtension, CancellationToken cancellationToken);
}

/// <summary>Stream backed by a temp file; dispose deletes the file.</summary>
public sealed class NormalizedAudio : IAsyncDisposable, IDisposable
{
    public NormalizedAudio(Stream stream, string fileName, string contentType, string tempPath)
    {
        Stream = stream;
        FileName = fileName;
        ContentType = contentType;
        TempPath = tempPath;
    }

    public Stream Stream { get; }

    public string FileName { get; }

    public string ContentType { get; }

    private string TempPath { get; }

    public void Dispose()
    {
        Stream.Dispose();
        TryDelete();
    }

    public async ValueTask DisposeAsync()
    {
        await Stream.DisposeAsync();
        TryDelete();
    }

    private void TryDelete()
    {
        try
        {
            if (File.Exists(TempPath))
                File.Delete(TempPath);
        }
        catch
        {
            // best effort
        }
    }
}
