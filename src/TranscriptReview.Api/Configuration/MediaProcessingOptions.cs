namespace TranscriptReview.Api.Configuration;

/// <summary>Configuration options for media file processing.</summary>
public class MediaProcessingOptions
{
    /// <summary>Configuration section name in appsettings.</summary>
    public const string SectionName = "MediaProcessing";

    /// <summary>Maximum allowed file size in megabytes. Defaults to 2048 MB (2 GB).</summary>
    public long MaxFileSizeMb { get; set; } = 2048;

    /// <summary>Path to the FFmpeg executable. Defaults to "ffmpeg" (assumes it is on PATH).</summary>
    public string FfmpegPath { get; set; } = "ffmpeg";

    /// <summary>Max file size in bytes, derived from MaxFileSizeMb.</summary>
    public long MaxFileSizeBytes => MaxFileSizeMb * 1024 * 1024;
}
