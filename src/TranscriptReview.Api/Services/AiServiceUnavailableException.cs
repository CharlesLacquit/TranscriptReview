namespace TranscriptReview.Api.Services;

/// <summary>
/// Thrown when the AI transcription service is unreachable and fallback mode is disabled.
/// Mapped to HTTP 503 Service Unavailable by the exception handling middleware.
/// </summary>
public class AiServiceUnavailableException : Exception
{
    /// <summary>Initializes a new instance of <see cref="AiServiceUnavailableException"/>.</summary>
    public AiServiceUnavailableException(string message, Exception? innerException = null)
        : base(message, innerException) { }
}
