namespace TranscriptReview.Api.Models;

/// <summary>Response returned after a transcription job is accepted.</summary>
public class TranscriptionJobResponse
{
    /// <summary>Job status: Accepted, Processing, Completed, Failed.</summary>
    public required string Status { get; set; }

    /// <summary>Human-readable status message.</summary>
    public required string Message { get; set; }

    /// <summary>Original filename as submitted.</summary>
    public string? FileName { get; set; }

    /// <summary>Whether the input was a video file (and audio was extracted).</summary>
    public bool AudioExtracted { get; set; }

    /// <summary>Duration of processing in milliseconds, if known.</summary>
    public long? ProcessingMs { get; set; }
}
