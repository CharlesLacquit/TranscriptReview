namespace TranscriptReview.Web.Models;

using System.Text.Json.Serialization;

public class TranscriptionOutput
{
    [JsonPropertyName("mode")]
    public string Mode { get; set; } = "";

    [JsonPropertyName("title")]
    public string Title { get; set; } = "";

    [JsonPropertyName("meetingDate")]
    public string MeetingDate { get; set; } = "";

    [JsonPropertyName("duration")]
    public string Duration { get; set; } = "";

    [JsonPropertyName("speakerCount")]
    public int SpeakerCount { get; set; }

    [JsonPropertyName("generatedAt")]
    public string GeneratedAt { get; set; } = "";

    [JsonPropertyName("language")]
    public string Language { get; set; } = "";

    [JsonPropertyName("speakerSummaries")]
    public List<SpeakerSummary> SpeakerSummaries { get; set; } = new();

    [JsonPropertyName("sections")]
    public List<TranscriptSection> Sections { get; set; } = new();

    [JsonPropertyName("segments")]
    public List<TranscriptSegment> Segments { get; set; } = new();

    [JsonPropertyName("disclaimer")]
    public string Disclaimer { get; set; } = "";
}
