using System.Collections.Frozen;

namespace TranscriptionApi.Infrastructure;

internal static class DefaultAudioFormats
{
    internal static readonly string[] AllowedExtensions =
    [
        ".mp3", ".mpga", ".m4a", ".aac", ".wav", ".flac", ".aiff", ".aif", ".caf",
        ".ogg", ".opus", ".webm", ".mp4", ".mpeg", ".wma",
    ];

    internal static readonly string[] NormalizeExtensions =
    [
        ".aac", ".wma", ".aiff", ".aif", ".caf", ".opus", ".mp4",
    ];

    internal static readonly FrozenSet<string> DefaultAllowedFrozen =
        AllowedExtensions.ToFrozenSet(StringComparer.Ordinal);

    internal static readonly FrozenSet<string> DefaultNormalizeFrozen =
        NormalizeExtensions.ToFrozenSet(StringComparer.Ordinal);
}
