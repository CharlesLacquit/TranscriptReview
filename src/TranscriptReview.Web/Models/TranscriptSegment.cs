namespace TranscriptReview.Web.Models;

using System.Text.Json.Serialization;

public class TranscriptSegment
{
    [JsonPropertyName("start")]
    public double Start { get; set; }

    [JsonPropertyName("end")]
    public double End { get; set; }

    [JsonPropertyName("text")]
    public string Text { get; set; } = "";

    [JsonPropertyName("speaker")]
    public string Speaker { get; set; } = "";
}
