namespace TranscriptReview.Web.Models;

using System.Text.Json.Serialization;

public class SpeakerSummary
{
    [JsonPropertyName("speaker")]
    public string Speaker { get; set; } = "";

    [JsonPropertyName("segmentCount")]
    public int SegmentCount { get; set; }

    [JsonPropertyName("mostActive")]
    public bool MostActive { get; set; }
}
