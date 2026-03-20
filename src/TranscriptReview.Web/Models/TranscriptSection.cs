namespace TranscriptReview.Web.Models;

using System.Text.Json.Serialization;

public class TranscriptSection
{
    [JsonPropertyName("sectionNumber")]
    public int SectionNumber { get; set; }

    [JsonPropertyName("timestamp")]
    public string Timestamp { get; set; } = "";

    [JsonPropertyName("segments")]
    public List<TranscriptSegment> Segments { get; set; } = new();
}
