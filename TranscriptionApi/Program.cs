using Microsoft.AspNetCore.Http.Features;
using TranscriptionApi.Application;
using TranscriptionApi.Infrastructure;
using TranscriptionApi.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddEnvironmentVariables();

// If OpenAi:ApiKey is unset, accept OPENAI_API_KEY (same idea as docker-compose) for local `dotnet run`.
var openAiFromStandardEnv = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
if (string.IsNullOrWhiteSpace(builder.Configuration["OpenAi:ApiKey"])
    && !string.IsNullOrWhiteSpace(openAiFromStandardEnv))
{
    builder.Configuration.AddInMemoryCollection(
        new Dictionary<string, string?> { ["OpenAi:ApiKey"] = openAiFromStandardEnv });
}

var maxUpload = builder.Configuration.GetSection(AudioFormatOptions.SectionName).GetValue<long?>("MaxUploadBytes")
                ?? 25L * 1024 * 1024;

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = maxUpload;
    options.MultipartHeadersLengthLimit = 32_768;
});

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = maxUpload;
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c => c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo { Title = "Transcription API", Version = "v1" }));

builder.Services.AddTranscriptionInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
app.MapGet("/health/ready", () => Results.Ok(new { status = "ready" }));

app.MapControllers();

app.Run();

public partial class Program
{
}
