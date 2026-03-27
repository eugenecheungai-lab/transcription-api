using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TranscriptionApi.Application;
using TranscriptionApi.Infrastructure;
using Xunit;

namespace TranscriptionApi.Tests;

public sealed class FfmpegAudioNormalizerTests
{
    [Theory]
    [InlineData(".mp4")]
    [InlineData(".aac")]
    [InlineData(".MP4")]
    public void Requires_normalization_for_configured_extensions(string ext)
    {
        var normalizer = new FfmpegAudioNormalizer(
            Options.Create(new AudioFormatOptions { NormalizeExtensions = [".mp4", ".aac"] }),
            Options.Create(new FfmpegOptions()),
            NullLogger<FfmpegAudioNormalizer>.Instance);

        Assert.True(normalizer.RequiresNormalization(ext));
    }

    [Fact]
    public void Does_not_normalize_mp3_when_not_listed()
    {
        var normalizer = new FfmpegAudioNormalizer(
            Options.Create(new AudioFormatOptions { NormalizeExtensions = [] }),
            Options.Create(new FfmpegOptions()),
            NullLogger<FfmpegAudioNormalizer>.Instance);

        Assert.False(normalizer.RequiresNormalization(".mp3"));
    }
}
