namespace TranscriptReview.Api.Validation;

/// <summary>Defines allowed media file extensions and their corresponding MIME types.</summary>
public static class AllowedMediaTypes
{
    /// <summary>Maps audio file extensions to their allowed MIME types.</summary>
    public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> AudioTypes =
        new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase)
        {
            [".mp3"]  = new[] { "audio/mpeg", "audio/mp3" },
            [".wav"]  = new[] { "audio/wav", "audio/wave", "audio/x-wav" },
            [".m4a"]  = new[] { "audio/mp4", "audio/x-m4a", "audio/m4a" },
            [".ogg"]  = new[] { "audio/ogg" },
            [".flac"] = new[] { "audio/flac", "audio/x-flac" },
        };

    /// <summary>Maps video file extensions to their allowed MIME types.</summary>
    public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> VideoTypes =
        new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase)
        {
            [".mp4"]  = new[] { "video/mp4" },
            [".mkv"]  = new[] { "video/x-matroska", "video/mkv" },
            [".mov"]  = new[] { "video/quicktime" },
            [".avi"]  = new[] { "video/x-msvideo", "video/avi" },
            [".webm"] = new[] { "video/webm" },
        };

    /// <summary>All allowed audio file extensions.</summary>
    public static readonly IReadOnlySet<string> AudioExtensions =
        new HashSet<string>(AudioTypes.Keys, StringComparer.OrdinalIgnoreCase);

    /// <summary>All allowed video file extensions.</summary>
    public static readonly IReadOnlySet<string> VideoExtensions =
        new HashSet<string>(VideoTypes.Keys, StringComparer.OrdinalIgnoreCase);

    /// <summary>All allowed media file extensions (audio and video combined).</summary>
    public static readonly IReadOnlySet<string> AllExtensions =
        new HashSet<string>(AudioTypes.Keys.Concat(VideoTypes.Keys), StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets all allowed MIME types for a given extension, or null if extension is unknown.</summary>
    public static IReadOnlyList<string>? GetAllowedMimeTypes(string extension)
    {
        if (AudioTypes.TryGetValue(extension, out var audioMimes))
            return audioMimes;
        if (VideoTypes.TryGetValue(extension, out var videoMimes))
            return videoMimes;
        return null;
    }

    /// <summary>Returns true if the given extension is a video extension.</summary>
    public static bool IsVideo(string extension) =>
        VideoExtensions.Contains(extension);

    /// <summary>Returns true if the given extension is an audio extension.</summary>
    public static bool IsAudio(string extension) =>
        AudioExtensions.Contains(extension);
}
