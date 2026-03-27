using System.Collections.Frozen;
using Microsoft.Extensions.Options;
using TranscriptionApi.Application;

namespace TranscriptionApi.Infrastructure;

public sealed class AudioFormatValidator : IAudioFormatValidator
{
    private readonly FrozenSet<string> _allowed;
    private readonly FrozenSet<string>? _contentTypes;
    private readonly long _maxBytes;

    public AudioFormatValidator(IOptions<AudioFormatOptions> options)
    {
        var o = options.Value;
        _maxBytes = o.MaxUploadBytes;
        var allowedSource = o.AllowedExtensions.Length > 0 ? o.AllowedExtensions : DefaultAudioFormats.AllowedExtensions;
        _allowed = BuildAllowedExtensionSet(allowedSource);
        _contentTypes = o.AllowedContentTypes is { Length: > 0 }
            ? FrozenSet.ToFrozenSet(
                o.AllowedContentTypes.Select(static s => s.Split(';', 2)[0].Trim().ToLowerInvariant()),
                StringComparer.Ordinal)
            : null;
    }

    public string? Validate(string fileName, string? contentType, long? contentLength)
    {
        if (contentLength is > 0 && contentLength > _maxBytes)
            return $"File exceeds maximum size of {_maxBytes} bytes.";

        var ext = GetExtension(fileName);
        if (string.IsNullOrEmpty(ext))
            return "File must have an audio extension.";

        if (!_allowed.Contains(ext))
            return $"Extension '{ext}' is not accepted.";

        if (_contentTypes is not null && !string.IsNullOrWhiteSpace(contentType))
        {
            var ct = contentType.Split(';', 2)[0].Trim().ToLowerInvariant();
            if (!_contentTypes.Contains(ct))
                return $"Content-Type '{contentType}' is not accepted for this endpoint.";
        }

        return null;
    }

    private static FrozenSet<string> BuildAllowedExtensionSet(IEnumerable<string> extensions)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        foreach (var e in extensions)
        {
            var n = e.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(n))
                continue;
            if (!n.StartsWith('.'))
                n = "." + n;
            set.Add(n);
        }

        return FrozenSet.ToFrozenSet(set, StringComparer.Ordinal);
    }

    private static string GetExtension(string fileName)
    {
        var name = Path.GetFileName(fileName);
        var ext = Path.GetExtension(name);
        return string.IsNullOrEmpty(ext) ? "" : ext.ToLowerInvariant();
    }
}
