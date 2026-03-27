namespace TranscriptionApi.Infrastructure;

public sealed class FfmpegOptions
{
    public const string SectionName = "Ffmpeg";

    public string ExecutablePath { get; set; } = "ffmpeg";

    public int TimeoutSeconds { get; set; } = 600;
}
