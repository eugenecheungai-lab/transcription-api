using Microsoft.Extensions.Options;
using TranscriptionApi.Application;
using TranscriptionApi.Infrastructure;
using Xunit;

namespace TranscriptionApi.Tests;

public sealed class AudioFormatValidatorTests
{
    [Fact]
    public void Rejects_unknown_extension()
    {
        var validator = CreateValidator(new AudioFormatOptions { AllowedExtensions = [".mp3"], MaxUploadBytes = 1024 });
        var error = validator.Validate("a.xyz", "audio/xyz", 10);
        Assert.NotNull(error);
    }

    [Fact]
    public void Accepts_configured_extension_case_insensitively()
    {
        var validator = CreateValidator(new AudioFormatOptions { AllowedExtensions = [".Mp3"], MaxUploadBytes = 1024 });
        Assert.Null(validator.Validate("a.MP3", "audio/mpeg", 10));
    }

    [Fact]
    public void Rejects_oversize()
    {
        var validator = CreateValidator(new AudioFormatOptions { AllowedExtensions = [".mp3"], MaxUploadBytes = 100 });
        var error = validator.Validate("a.mp3", "audio/mpeg", 200);
        Assert.Contains("maximum size", error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Enforces_content_type_when_configured()
    {
        var validator = CreateValidator(new AudioFormatOptions
        {
            AllowedExtensions = [".mp3"],
            AllowedContentTypes = ["audio/mpeg"],
            MaxUploadBytes = 1024,
        });

        Assert.Null(validator.Validate("a.mp3", "audio/mpeg", 10));
        var error = validator.Validate("a.mp3", "video/mp4", 10);
        Assert.NotNull(error);
    }

    private static AudioFormatValidator CreateValidator(AudioFormatOptions options) =>
        new(Options.Create(options));
}
