namespace TranscriptReview.Api.Services;

/// <summary>Default implementation of <see cref="ITempFileManager"/> using the system temp directory.</summary>
public sealed class TempFileManager : ITempFileManager
{
    private readonly ILogger<TempFileManager> _logger;

    /// <summary>Initializes a new instance of <see cref="TempFileManager"/>.</summary>
    public TempFileManager(ILogger<TempFileManager> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc/>
    public string GetTempFilePath(string extension) =>
        Path.Combine(Path.GetTempPath(), $"tr_{Guid.NewGuid():N}{extension}");

    /// <inheritdoc/>
    public void SafeDelete(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return;

        try
        {
            File.Delete(path);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to delete temp file: {Path}", path);
        }
    }
}
