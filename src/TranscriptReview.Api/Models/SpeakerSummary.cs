namespace TranscriptReview.Api.Models;

/// <summary>Summary of a speaker's participation.</summary>
public record SpeakerSummary(
    string Speaker,
    int SegmentCount,
    bool MostActive
);
