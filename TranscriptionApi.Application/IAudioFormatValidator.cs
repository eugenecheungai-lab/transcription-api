namespace TranscriptionApi.Application;

public interface IAudioFormatValidator
{
    /// <summary>Returns null if valid; otherwise a short reason for 415.</summary>
    string? Validate(string fileName, string? contentType, long? contentLength);
}
