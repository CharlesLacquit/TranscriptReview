using TranscriptReview.Api.Models;

namespace TranscriptReview.Api.Services;

/// <summary>Client for communicating with the Python AI transcription service.</summary>
public interface IAiServiceClient
{
    /// <summary>
    /// Sends an audio file to the Python AI service for transcription and diarization.
    /// Returns the raw TranscriptResult.
    /// Throws HttpRequestException if the service is unreachable.
    /// </summary>
    /// <param name="audioFilePath">Absolute path to the WAV audio file.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The raw transcript result from the AI service.</returns>
    Task<TranscriptResult> TranscribeAsync(string audioFilePath, CancellationToken cancellationToken = default);

    /// <summary>Checks if the AI service is reachable.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if the service responds with 200 OK.</returns>
    Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default);
}
