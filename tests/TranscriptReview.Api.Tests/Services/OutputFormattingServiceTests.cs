using System.Text.Json;
using TranscriptReview.Api.Models;
using TranscriptReview.Api.Services;
using Xunit;

namespace TranscriptReview.Api.Tests.Services;

/// <summary>Unit tests for <see cref="OutputFormattingService"/>.</summary>
public class OutputFormattingServiceTests
{
    private readonly OutputFormattingService _service = new();

    private static TranscriptResult CreateResult(List<TranscriptSegment> segments, double duration = 300.0)
    {
        var speakers = segments.Select(s => s.Speaker).Distinct().Count();
        return new TranscriptResult(segments, duration, speakers, "test", "en");
    }

    [Fact]
    public void Format_BuildsSpeakerSummaries_WithCorrectCounts()
    {
        var segments = new List<TranscriptSegment>
        {
            new(10, 20, "Hello.", "Speaker 1"),
            new(21, 30, "Hi there.", "Speaker 1"),
            new(31, 40, "Welcome.", "Speaker 1"),
            new(41, 50, "Thanks.", "Speaker 2"),
            new(51, 60, "Sure.", "Speaker 2"),
            new(61, 70, "Good.", "Speaker 3")
        };

        var result = CreateResult(segments);
        var output = _service.Format(result, "test", "Test Meeting", "2026-01-01");

        Assert.Equal(3, output.SpeakerSummaries.Count);

        var s1 = output.SpeakerSummaries.First(s => s.Speaker == "Speaker 1");
        Assert.Equal(3, s1.SegmentCount);
        Assert.True(s1.MostActive);

        var s2 = output.SpeakerSummaries.First(s => s.Speaker == "Speaker 2");
        Assert.Equal(2, s2.SegmentCount);
        Assert.False(s2.MostActive);

        var s3 = output.SpeakerSummaries.First(s => s.Speaker == "Speaker 3");
        Assert.Equal(1, s3.SegmentCount);
        Assert.False(s3.MostActive);
    }

    [Fact]
    public void Format_DetectsSectionBreaks_FromSilenceGaps()
    {
        var segments = new List<TranscriptSegment>
        {
            new(10, 20, "First segment.", "Speaker 1"),
            new(21, 30, "Second segment.", "Speaker 1"),
            new(40, 50, "Third segment after 10s gap.", "Speaker 2")
        };

        var result = CreateResult(segments);
        var output = _service.Format(result, "test", null, null);

        Assert.Equal(2, output.Sections.Count);
        Assert.Equal(1, output.Sections[0].SectionNumber);
        Assert.Equal(2, output.Sections[1].SectionNumber);
    }

    [Fact]
    public void Format_NoGaps_SingleSection()
    {
        var segments = new List<TranscriptSegment>
        {
            new(10, 20, "First.", "Speaker 1"),
            new(21, 30, "Second.", "Speaker 1"),
            new(31, 40, "Third.", "Speaker 2")
        };

        var result = CreateResult(segments);
        var output = _service.Format(result, "test", null, null);

        Assert.Single(output.Sections);
        Assert.Equal(1, output.Sections[0].SectionNumber);
    }

    [Fact]
    public void Format_SetsTitleToDefault_WhenNull()
    {
        var segments = new List<TranscriptSegment>
        {
            new(10, 20, "Hello.", "Speaker 1")
        };

        var result = CreateResult(segments);
        var output = _service.Format(result, "test", null, null);

        Assert.Equal("Untitled Proceedings", output.Title);
        Assert.Equal("Not specified", output.MeetingDate);
    }

    [Fact]
    public void Format_FormatsDuration_Correctly()
    {
        var segments = new List<TranscriptSegment>
        {
            new(10, 20, "Hello.", "Speaker 1")
        };

        var result = CreateResult(segments, duration: 4980.0);
        var output = _service.Format(result, "test", null, null);

        Assert.Equal("1 hour 23 minutes", output.Duration);
    }

    [Fact]
    public void ToMarkdown_ContainsDisclaimer()
    {
        var segments = new List<TranscriptSegment>
        {
            new(10, 20, "Hello.", "Speaker 1")
        };

        var result = CreateResult(segments);
        var output = _service.Format(result, "test", "Test", null);
        var markdown = _service.ToMarkdown(output);

        Assert.Contains("DISCLAIMER", markdown);
        Assert.Contains("WhisperX", markdown);
        Assert.Contains("pyannote.audio", markdown);
    }

    [Fact]
    public void ToMarkdown_ContainsTimestamps()
    {
        var segments = new List<TranscriptSegment>
        {
            new(150, 165, "A segment at two and a half minutes.", "Speaker 1")
        };

        var result = CreateResult(segments);
        var output = _service.Format(result, "test", null, null);
        var markdown = _service.ToMarkdown(output);

        Assert.Contains("[00:02:30]", markdown);
    }

    [Fact]
    public void ToJson_IsValidJson()
    {
        var segments = new List<TranscriptSegment>
        {
            new(10, 20, "Hello.", "Speaker 1"),
            new(25, 35, "World.", "Speaker 2")
        };

        var result = CreateResult(segments);
        var output = _service.Format(result, "test", "Test", "2026-01-01");
        var json = _service.ToJson(output);

        // Should not throw — valid JSON
        var deserialized = JsonSerializer.Deserialize<JsonElement>(json);
        Assert.Equal(JsonValueKind.Object, deserialized.ValueKind);

        // Verify camelCase property names
        Assert.True(deserialized.TryGetProperty("mode", out _));
        Assert.True(deserialized.TryGetProperty("title", out _));
        Assert.True(deserialized.TryGetProperty("speakerCount", out _));
        Assert.True(deserialized.TryGetProperty("speakerSummaries", out _));
    }
}
