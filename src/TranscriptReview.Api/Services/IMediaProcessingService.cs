namespace TranscriptReview.Api.Services;

/// <summary>Processes media files using FFmpeg to produce a normalized WAV audio file.</summary>
public interface IMediaProcessingService
{
    /// <summary>
    /// If the file is a video, extracts mono 16 kHz WAV audio using FFmpeg.
    /// If the file is already audio, copies it to a temp WAV path for consistency.
    /// Returns the path to the extracted/copied WAV file.
    /// </summary>
    /// <param name="inputPath">Absolute path to the source media file.</param>
    /// <param name="originalFileName">Original filename (used to determine media type by extension).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Absolute path to the output WAV file in the temp directory.</returns>
    /// <exception cref="InvalidOperationException">Thrown when FFmpeg exits with a non-zero exit code.</exception>
    /// <exception cref="TimeoutException">Thrown when FFmpeg processing exceeds the timeout period.</exception>
    Task<string> ExtractAudioAsync(
        string inputPath,
        string originalFileName,
        CancellationToken cancellationToken = default);
}
