using TranscriptReview.Api.Models;

namespace TranscriptReview.Api.Services;

/// <summary>Provides pre-computed demo transcript data from embedded resources.</summary>
public interface IDemoTranscriptProvider
{
    /// <summary>Loads the pre-computed demo transcript from embedded resources.</summary>
    /// <returns>A demo transcript result with realistic school board meeting data.</returns>
    TranscriptResult GetDemoTranscript();
}
