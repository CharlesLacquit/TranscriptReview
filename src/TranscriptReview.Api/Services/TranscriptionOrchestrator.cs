using Microsoft.Extensions.Options;
using TranscriptReview.Api.Configuration;
using TranscriptReview.Api.Models;

namespace TranscriptReview.Api.Services;

/// <summary>
/// Core orchestration logic that routes transcription requests through demo mode,
/// live AI processing, or fallback depending on configuration and service availability.
/// </summary>
public sealed class TranscriptionOrchestrator : ITranscriptionOrchestrator
{
    private readonly AiServiceOptions _options;
    private readonly IAiServiceClient _aiClient;
    private readonly IDemoTranscriptProvider _demoProvider;
    private readonly IOutputFormattingService _outputFormatter;
    private readonly ILogger<TranscriptionOrchestrator> _logger;

    /// <summary>Initializes a new instance of <see cref="TranscriptionOrchestrator"/>.</summary>
    public TranscriptionOrchestrator(
        IOptions<AiServiceOptions> options,
        IAiServiceClient aiClient,
        IDemoTranscriptProvider demoProvider,
        IOutputFormattingService outputFormatter,
        ILogger<TranscriptionOrchestrator> logger)
    {
        _options = options.Value;
        _aiClient = aiClient;
        _demoProvider = demoProvider;
        _outputFormatter = outputFormatter;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<TranscriptionOutput> ProcessAsync(
        string audioFilePath,
        string? title,
        string? meetingDate,
        CancellationToken cancellationToken = default)
    {
        TranscriptResult result;
        string mode;

        if (_options.DemoMode)
        {
            _logger.LogInformation("Demo mode enabled — returning pre-computed transcript");
            result = _demoProvider.GetDemoTranscript();
            mode = "demo";
        }
        else
        {
            try
            {
                _logger.LogInformation("Sending audio to AI service for transcription");
                result = await _aiClient.TranscribeAsync(audioFilePath, cancellationToken);
                mode = "live";
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                if (_options.AllowFallbackOnFailure)
                {
                    _logger.LogWarning(ex,
                        "AI service unavailable — falling back to demo transcript (AllowFallbackOnFailure=true)");
                    result = _demoProvider.GetDemoTranscript();
                    mode = "fallback";
                }
                else
                {
                    _logger.LogError(ex,
                        "AI service unavailable and fallback is disabled (AllowFallbackOnFailure=false)");
                    throw new AiServiceUnavailableException(
                        "The AI transcription service is currently unavailable. Please try again later.", ex);
                }
            }
        }

        return _outputFormatter.Format(result, mode, title, meetingDate);
    }
}
