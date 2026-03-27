using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TranscriptionApi.Application;

namespace TranscriptionApi.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddTranscriptionInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OpenAiOptions>(configuration.GetSection(OpenAiOptions.SectionName));
        services.Configure<FfmpegOptions>(configuration.GetSection(FfmpegOptions.SectionName));
        services.Configure<AudioFormatOptions>(configuration.GetSection(AudioFormatOptions.SectionName));

        services.PostConfigure<AudioFormatOptions>(o =>
        {
            o.AllowedExtensions ??= Array.Empty<string>();
            o.NormalizeExtensions ??= Array.Empty<string>();
            if (o.AllowedExtensions.Length == 0)
                o.AllowedExtensions = DefaultAudioFormats.AllowedExtensions;
            if (o.NormalizeExtensions.Length == 0)
                o.NormalizeExtensions = DefaultAudioFormats.NormalizeExtensions;
        });

        services.AddSingleton<IAudioFormatValidator, AudioFormatValidator>();
        services.AddSingleton<IAudioNormalizer, FfmpegAudioNormalizer>();

        services.AddHttpClient<OpenAiTranscriptionBackend>((sp, client) =>
        {
            var o = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<OpenAiOptions>>().Value;
            var baseUrl = string.IsNullOrWhiteSpace(o.BaseUrl) ? "https://api.openai.com/v1/" : o.BaseUrl;
            client.BaseAddress = new Uri(baseUrl.EndsWith('/') ? baseUrl : baseUrl + "/");
            client.Timeout = TimeSpan.FromSeconds(Math.Max(30, o.TimeoutSeconds));
        });

        services.AddSingleton<LocalTranscriptionBackendStub>();
        services.AddScoped<TranscribeUseCase>();
        services.AddScoped<ITranscribeUseCase>(sp => sp.GetRequiredService<TranscribeUseCase>());

        return services;
    }
}
