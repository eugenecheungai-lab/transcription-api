namespace TranscriptionApi.Application;

public sealed class AudioFormatOptions
{
    public const string SectionName = "Audio";

    /// <summary>Maximum upload size in bytes (default 25 MiB).</summary>
    public long MaxUploadBytes { get; set; } = 25L * 1024 * 1024;

    /// <summary>All accepted extensions, lowercase with leading dot.</summary>
    public string[] AllowedExtensions { get; set; } = [];

    /// <summary>Extensions that must be normalized via FFmpeg before cloud transcription.</summary>
    public string[] NormalizeExtensions { get; set; } = [];

    /// <summary>Optional allow-list of content-types; when empty, only extension is enforced.</summary>
    public string[]? AllowedContentTypes { get; set; }
}
