namespace TranscriptReview.Api.Models;

/// <summary>A single transcript segment with timestamp and speaker label.</summary>
public record TranscriptSegment(
    double Start,
    double End,
    string Text,
    string Speaker
);
