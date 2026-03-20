namespace TranscriptReview.Api.Models;

/// <summary>A section break in the transcript, detected from silence gaps.</summary>
public record TranscriptSection(
    int SectionNumber,
    string Timestamp,
    List<TranscriptSegment> Segments
);
