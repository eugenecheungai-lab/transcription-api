namespace TranscriptionApi.Application;

public sealed class LocalTranscriptionNotAvailableException : Exception
{
    public LocalTranscriptionNotAvailableException()
        : base("Local transcription is not configured.")
    {
    }
}
