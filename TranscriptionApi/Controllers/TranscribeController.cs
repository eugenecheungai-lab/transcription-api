using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using TranscriptionApi.Application;
using TranscriptionApi.Contracts;

namespace TranscriptionApi.Controllers;

[ApiController]
[Route("v1")]
public sealed class TranscribeController : ControllerBase
{
    private readonly ITranscribeUseCase _useCase;
    private readonly ILogger<TranscribeController> _logger;
    private readonly long _maxUploadBytes;

    public TranscribeController(
        ITranscribeUseCase useCase,
        IOptions<AudioFormatOptions> audioOptions,
        ILogger<TranscribeController> logger)
    {
        _useCase = useCase;
        _logger = logger;
        _maxUploadBytes = audioOptions.Value.MaxUploadBytes;
    }

    /// <summary>Transcribe an uploaded audio file (multipart form-data).</summary>
    [HttpPost("transcribe")]
    [ProducesResponseType(typeof(TranscriptionResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status415UnsupportedMediaType)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status501NotImplemented)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> TranscribeAsync(CancellationToken cancellationToken)
    {
        if (!Request.HasFormContentType)
            return Problem(detail: "Expected multipart/form-data.", statusCode: StatusCodes.Status400BadRequest);

        var form = await Request.ReadFormAsync(cancellationToken).ConfigureAwait(false);
        if (form.Files.GetFile("file") is not { } file || file.Length == 0)
            return Problem(detail: "Missing non-empty form part 'file'.", statusCode: StatusCodes.Status400BadRequest);

        if (file.Length > _maxUploadBytes)
        {
            return Problem(
                detail: $"File exceeds maximum size of {_maxUploadBytes} bytes.",
                statusCode: StatusCodes.Status413PayloadTooLarge);
        }

        var model = form["model"].ToString();
        if (string.IsNullOrWhiteSpace(model))
            model = "whisper-1";

        var language = form["language"].ToString();
        if (string.IsNullOrWhiteSpace(language))
            language = null;

        var backend = ParseBackend(form["backend"].ToString(), Request.Query["backend"].ToString());

        var responseFormat = ParseResponseFormat(form["response_format"].ToString(), Request.Query["response_format"].ToString());

        var headerKey = Request.Headers["X-OpenAI-Api-Key"].FirstOrDefault()
            ?? Request.Headers["X-OpenAI-API-Key"].FirstOrDefault();

        var options = new TranscriptionOptions
        {
            Model = model,
            Language = language,
            Backend = backend,
            ResponseFormat = responseFormat,
            OpenAiApiKey = string.IsNullOrWhiteSpace(headerKey) ? null : headerKey,
        };

        try
        {
            await using var stream = file.OpenReadStream();
            var result = await _useCase.ExecuteAsync(
                    stream,
                    file.FileName,
                    file.ContentType,
                    file.Length,
                    options,
                    cancellationToken)
                .ConfigureAwait(false);

            return Ok(TranscriptionResponseDto.From(result));
        }
        catch (InvalidAudioException ex)
        {
            return Problem(detail: ex.Message, statusCode: StatusCodes.Status415UnsupportedMediaType);
        }
        catch (LocalTranscriptionNotAvailableException ex)
        {
            return Problem(detail: ex.Message, statusCode: StatusCodes.Status501NotImplemented);
        }
        catch (TranscriptionProviderException ex)
        {
            _logger.LogWarning(ex, "Transcription provider error");
            return Problem(detail: ex.Message, statusCode: StatusCodes.Status502BadGateway);
        }
        catch (TimeoutException ex)
        {
            _logger.LogWarning(ex, "Normalization or upstream timed out");
            return Problem(detail: ex.Message, statusCode: StatusCodes.Status504GatewayTimeout);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("ffmpeg", StringComparison.OrdinalIgnoreCase)
                                                   || ex.Message.Contains("normalization", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning(ex, "Normalization failed");
            return Problem(detail: ex.Message, statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    private static TranscriptionBackend ParseBackend(string formValue, string queryValue)
    {
        var raw = !string.IsNullOrWhiteSpace(formValue) ? formValue : queryValue;
        return raw.Trim().ToLowerInvariant() switch
        {
            "local" => TranscriptionBackend.Local,
            "cloud" => TranscriptionBackend.Cloud,
            "auto" => TranscriptionBackend.Auto,
            _ => TranscriptionBackend.Auto,
        };
    }

    private static TranscriptionResponseFormat ParseResponseFormat(string formValue, string queryValue)
    {
        var raw = !string.IsNullOrWhiteSpace(formValue) ? formValue : queryValue;
        return raw.Trim().ToLowerInvariant() switch
        {
            "verbose_json" or "verbose-json" or "verbose" => TranscriptionResponseFormat.VerboseJson,
            "text" => TranscriptionResponseFormat.Text,
            _ => TranscriptionResponseFormat.Json,
        };
    }
}
