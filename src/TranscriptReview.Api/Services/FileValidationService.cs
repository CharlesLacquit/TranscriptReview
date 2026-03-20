using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using TranscriptReview.Api.Configuration;
using TranscriptReview.Api.Validation;

namespace TranscriptReview.Api.Services;

/// <summary>Default implementation of <see cref="IFileValidationService"/>.</summary>
public sealed class FileValidationService : IFileValidationService
{
    private const string OctetStreamContentType = "application/octet-stream";

    private readonly MediaProcessingOptions _options;
    private readonly ILogger<FileValidationService> _logger;

    /// <summary>Initializes a new instance of <see cref="FileValidationService"/>.</summary>
    public FileValidationService(
        IOptions<MediaProcessingOptions> options,
        ILogger<FileValidationService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> Validate(IFormFile file)
    {
        var errors = new List<string>();

        // 1. File must not be null or empty
        if (file is null || file.Length == 0)
        {
            errors.Add("File must not be null or empty.");
            return errors; // Cannot continue validation without a file
        }

        var extension = Path.GetExtension(file.FileName);

        // 2. Extension must be in allowed list
        if (!AllowedMediaTypes.AllExtensions.Contains(extension))
        {
            errors.Add($"File extension '{extension}' is not allowed. Supported extensions: {string.Join(", ", AllowedMediaTypes.AllExtensions.Order())}.");
        }
        else
        {
            // 3. Content-Type validation (only when extension is known)
            var contentType = file.ContentType?.Trim();
            if (string.Equals(contentType, OctetStreamContentType, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogInformation(
                    "File '{FileName}' uploaded with content type '{ContentType}'. MIME validation skipped.",
                    file.FileName, contentType);
            }
            else
            {
                var allowedMimes = AllowedMediaTypes.GetAllowedMimeTypes(extension);
                if (allowedMimes is not null && !allowedMimes.Any(m =>
                        string.Equals(m, contentType, StringComparison.OrdinalIgnoreCase)))
                {
                    errors.Add(
                        $"Content type '{contentType}' is not valid for extension '{extension}'. " +
                        $"Expected one of: {string.Join(", ", allowedMimes)}.");
                }
            }
        }

        // 4. File size must not exceed the configured limit
        if (file.Length > _options.MaxFileSizeBytes)
        {
            errors.Add(
                $"File size {file.Length:N0} bytes exceeds the maximum allowed size of " +
                $"{_options.MaxFileSizeMb} MB ({_options.MaxFileSizeBytes:N0} bytes).");
        }

        return errors;
    }
}
