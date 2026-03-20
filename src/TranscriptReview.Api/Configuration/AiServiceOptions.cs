namespace TranscriptReview.Api.Configuration;

/// <summary>Configuration options for the downstream AI transcription service.</summary>
public class AiServiceOptions
{
    /// <summary>Configuration section name in appsettings.</summary>
    public const string SectionName = "AiService";

    /// <summary>Base URL of the AI transcription service. Defaults to localhost:8000.</summary>
    public string BaseUrl { get; set; } = "http://localhost:8000";

    /// <summary>HTTP request timeout in seconds. Defaults to 600 seconds (10 minutes).</summary>
    public int TimeoutSeconds { get; set; } = 600;

    /// <summary>When true, returns a demo/stub response instead of calling the real AI service.</summary>
    public bool DemoMode { get; set; } = false;

    /// <summary>When true, returns a fallback response if the AI service call fails.</summary>
    public bool AllowFallbackOnFailure { get; set; } = false;
}
