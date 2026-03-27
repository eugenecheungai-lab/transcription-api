namespace TranscriptionApi.Application;

public sealed class InvalidAudioException : Exception
{
    public InvalidAudioException(string message)
        : base(message)
    {
    }
}
