namespace TranscriptReview.Api.Models;

/// <summary>
/// Complete transcription output including metadata, speaker summary,
/// sections, and the processing mode indicator.
/// </summary>
public record TranscriptionOutput
{
    /// <summary>Processing mode: "demo", "live", or "fallback".</summary>
    public required string Mode { get; init; }

    /// <summary>Meeting title or "Untitled Proceedings".</summary>
    public required string Title { get; init; }

    /// <summary>Meeting date or "Not specified".</summary>
    public required string MeetingDate { get; init; }

    /// <summary>Formatted duration string (e.g., "1 hour 23 minutes").</summary>
    public required string Duration { get; init; }

    /// <summary>Total number of distinct speakers identified.</summary>
    public required int SpeakerCount { get; init; }

    /// <summary>Date/time when the transcript was generated.</summary>
    public required string GeneratedAt { get; init; }

    /// <summary>Detected language code.</summary>
    public required string Language { get; init; }

    /// <summary>Per-speaker segment counts.</summary>
    public required List<SpeakerSummary> SpeakerSummaries { get; init; }

    /// <summary>Transcript organized into sections.</summary>
    public required List<TranscriptSection> Sections { get; init; }

    /// <summary>All segments in order (flat list for JSON export convenience).</summary>
    public required List<TranscriptSegment> Segments { get; init; }

    /// <summary>Standard disclaimer text.</summary>
    public required string Disclaimer { get; init; }
}
