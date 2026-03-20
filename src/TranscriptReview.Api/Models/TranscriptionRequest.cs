namespace TranscriptReview.Api.Models;

/// <summary>Metadata submitted with a transcription job.</summary>
public class TranscriptionRequest
{
    /// <summary>Optional meeting title. Displayed in the draft output.</summary>
    public string? Title { get; set; }

    /// <summary>Optional meeting date string. Displayed in the draft output.</summary>
    public string? Date { get; set; }
}
