namespace TranscriptReview.Api.Models;

/// <summary>Raw result from the AI transcription service.</summary>
public record TranscriptResult(
    List<TranscriptSegment> Segments,
    double Duration,
    int SpeakerCount,
    string Mode,
    string Language
);
