namespace TranscriptionApi.Application;

public sealed class TranscriptionProviderException : Exception
{
    public TranscriptionProviderException(string message, Exception? inner = null)
        : base(message, inner)
    {
    }
}
