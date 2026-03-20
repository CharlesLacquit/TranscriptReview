namespace TranscriptReview.Api.Services;

/// <summary>Manages temporary file paths used during media processing.</summary>
public interface ITempFileManager
{
    /// <summary>Creates a unique temp file path with the given extension. Does not create the file.</summary>
    /// <param name="extension">File extension including the leading dot, e.g. ".wav".</param>
    /// <returns>An absolute path to a non-existent temp file.</returns>
    string GetTempFilePath(string extension);

    /// <summary>Safely deletes a temp file, suppressing errors if it does not exist.</summary>
    /// <param name="path">The path of the file to delete. Null or empty paths are ignored.</param>
    void SafeDelete(string? path);
}
