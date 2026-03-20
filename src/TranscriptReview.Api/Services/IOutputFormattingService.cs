using TranscriptReview.Api.Models;

namespace TranscriptReview.Api.Services;

/// <summary>Formats raw transcript results into structured output with Markdown and JSON export.</summary>
public interface IOutputFormattingService
{
    /// <summary>Formats a raw transcript result into a complete output with metadata.</summary>
    /// <param name="result">The raw transcript result from the AI service or demo provider.</param>
    /// <param name="mode">Processing mode: "demo", "live", or "fallback".</param>
    /// <param name="title">Optional meeting title.</param>
    /// <param name="meetingDate">Optional meeting date string.</param>
    /// <returns>A fully populated transcription output.</returns>
    TranscriptionOutput Format(TranscriptResult result, string mode, string? title, string? meetingDate);

    /// <summary>Renders the output as Markdown following the standard transcript format.</summary>
    /// <param name="output">The transcription output to render.</param>
    /// <returns>A Markdown-formatted string.</returns>
    string ToMarkdown(TranscriptionOutput output);

    /// <summary>Renders the output as formatted JSON.</summary>
    /// <param name="output">The transcription output to render.</param>
    /// <returns>A pretty-printed JSON string.</returns>
    string ToJson(TranscriptionOutput output);
}
