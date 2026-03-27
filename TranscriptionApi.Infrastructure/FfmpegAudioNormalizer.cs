using System.Collections.Frozen;
using System.Diagnostics;
using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TranscriptionApi.Application;

namespace TranscriptionApi.Infrastructure;

public sealed class FfmpegAudioNormalizer : IAudioNormalizer
{
    private readonly FrozenSet<string> _normalizeExtensions;
    private readonly FfmpegOptions _ffmpeg;
    private readonly ILogger<FfmpegAudioNormalizer> _logger;

    public FfmpegAudioNormalizer(IOptions<AudioFormatOptions> audioOptions, IOptions<FfmpegOptions> ffmpegOptions, ILogger<FfmpegAudioNormalizer> logger)
    {
        _ffmpeg = ffmpegOptions.Value;
        _logger = logger;
        var n = audioOptions.Value.NormalizeExtensions;
        var src = n.Length > 0 ? n : DefaultAudioFormats.NormalizeExtensions;
        _normalizeExtensions = ToFrozenExtSet(src);
    }

    public bool RequiresNormalization(string extension)
    {
        var ext = NormalizeExt(extension);
        return _normalizeExtensions.Contains(ext);
    }

    public async Task<NormalizedAudio> NormalizeToMp3Async(Stream source, string sourceExtension, CancellationToken cancellationToken)
    {
        var ext = NormalizeExt(sourceExtension);
        var tempDir = Path.Combine(Path.GetTempPath(), "TranscriptionApi");
        Directory.CreateDirectory(tempDir);
        var id = Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture);
        var inPath = Path.Combine(tempDir, $"in-{id}{ext}");
        var outPath = Path.Combine(tempDir, $"out-{id}.mp3");

        await using (var fs = new FileStream(inPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, FileOptions.Asynchronous | FileOptions.SequentialScan))
        {
            await source.CopyToAsync(fs, cancellationToken);
        }

        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = _ffmpeg.ExecutablePath,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            },
        };

        process.StartInfo.ArgumentList.Add("-nostdin");
        process.StartInfo.ArgumentList.Add("-hide_banner");
        process.StartInfo.ArgumentList.Add("-loglevel");
        process.StartInfo.ArgumentList.Add("error");
        process.StartInfo.ArgumentList.Add("-y");
        process.StartInfo.ArgumentList.Add("-i");
        process.StartInfo.ArgumentList.Add(inPath);
        process.StartInfo.ArgumentList.Add("-vn");
        process.StartInfo.ArgumentList.Add("-acodec");
        process.StartInfo.ArgumentList.Add("libmp3lame");
        process.StartInfo.ArgumentList.Add("-q:a");
        process.StartInfo.ArgumentList.Add("4");
        process.StartInfo.ArgumentList.Add(outPath);

        if (!process.Start())
        {
            TryDelete(inPath);
            throw new InvalidOperationException("Failed to start ffmpeg. Ensure ffmpeg is installed and on PATH.");
        }

        var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
        using var registration = cancellationToken.Register(() =>
        {
            try
            {
                if (!process.HasExited)
                    process.Kill(entireProcessTree: true);
            }
            catch
            {
                // ignore
            }
        });

        var timeout = TimeSpan.FromSeconds(Math.Max(30, _ffmpeg.TimeoutSeconds));
        try
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            linked.CancelAfter(timeout);
            await process.WaitForExitAsync(linked.Token);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
                TryKill(process);

            TryDelete(inPath);
            TryDelete(outPath);

            cancellationToken.ThrowIfCancellationRequested();
            throw new TimeoutException("ffmpeg conversion timed out.");
        }

        var stderr = await stderrTask.ConfigureAwait(false);
        TryDelete(inPath);

        if (process.ExitCode != 0)
        {
            TryDelete(outPath);
            _logger.LogWarning("ffmpeg exited with code {Code}: {Stderr}", process.ExitCode, stderr);
            throw new InvalidOperationException("Audio normalization failed.");
        }

        var readStream = new FileStream(
            outPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            65536,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        return new NormalizedAudio(readStream, $"normalized-{id}.mp3", "audio/mpeg", outPath);
    }

    private static void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
        }
        catch
        {
            // ignore
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // ignore
        }
    }

    private static FrozenSet<string> ToFrozenExtSet(IEnumerable<string> extensions)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        foreach (var e in extensions)
        {
            var n = NormalizeExt(e);
            if (!string.IsNullOrEmpty(n))
                set.Add(n);
        }

        return FrozenSet.ToFrozenSet(set, StringComparer.Ordinal);
    }

    private static string NormalizeExt(string extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
            return "";
        var n = extension.Trim().ToLowerInvariant();
        return n.StartsWith('.') ? n : "." + n;
    }
}
