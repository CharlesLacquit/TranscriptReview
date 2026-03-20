using TranscriptReview.Api.Models;

namespace TranscriptReview.Api.Services;

/// <summary>Orchestrates the transcription pipeline including demo mode and fallback logic.</summary>
public interface ITranscriptionOrchestrator
{
    /// <summary>
    /// Processes a transcription request according to the current configuration.
    /// Handles demo mode, live processing, and fallback behavior.
    /// </summary>
    /// <param name="audioFilePath">Path to the extracted WAV audio file.</param>
    /// <param name="title">Optional meeting title.</param>
    /// <param name="meetingDate">Optional meeting date string.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The fully formatted transcription output.</returns>
    /// <exception cref="AiServiceUnavailableException">
    /// Thrown when the AI service is unreachable and fallback mode is disabled.
    /// </exception>
    Task<TranscriptionOutput> ProcessAsync(
        string audioFilePath,
        string? title,
        string? meetingDate,
        CancellationToken cancellationToken = default);
}
