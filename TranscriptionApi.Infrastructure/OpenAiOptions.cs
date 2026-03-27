namespace TranscriptionApi.Infrastructure;

public sealed class OpenAiOptions
{
    public const string SectionName = "OpenAi";

    public string ApiKey { get; set; } = "";

    public string BaseUrl { get; set; } = "https://api.openai.com/v1/";

    public int TimeoutSeconds { get; set; } = 300;
}
