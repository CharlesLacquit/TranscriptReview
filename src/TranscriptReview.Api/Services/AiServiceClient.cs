using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Options;
using TranscriptReview.Api.Configuration;
using TranscriptReview.Api.Models;

namespace TranscriptReview.Api.Services;

/// <summary>HTTP client for the Python AI transcription service.</summary>
public sealed class AiServiceClient : IAiServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly AiServiceOptions _options;
    private readonly ILogger<AiServiceClient> _logger;

    private static readonly JsonSerializerOptions SnakeCaseOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    /// <summary>Initializes a new instance of <see cref="AiServiceClient"/>.</summary>
    public AiServiceClient(
        HttpClient httpClient,
        IOptions<AiServiceOptions> options,
        ILogger<AiServiceClient> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<TranscriptResult> TranscribeAsync(string audioFilePath, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Sending audio file '{FilePath}' to AI service at {BaseUrl}/transcribe",
            audioFilePath, _options.BaseUrl);

        using var content = new MultipartFormDataContent();
        var fileStream = File.OpenRead(audioFilePath);
        var streamContent = new StreamContent(fileStream);
        streamContent.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");
        content.Add(streamContent, "file", Path.GetFileName(audioFilePath));

        var response = await _httpClient.PostAsync("/transcribe", content, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var result = JsonSerializer.Deserialize<TranscriptResult>(json, SnakeCaseOptions)
            ?? throw new InvalidOperationException("AI service returned a null response.");

        _logger.LogInformation("AI service returned {SegmentCount} segments, duration {Duration}s",
            result.Segments.Count, result.Duration);

        return result;
    }

    /// <inheritdoc />
    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(5));

            var response = await _httpClient.GetAsync("/health", cts.Token);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "AI service health check failed");
            return false;
        }
    }
}
