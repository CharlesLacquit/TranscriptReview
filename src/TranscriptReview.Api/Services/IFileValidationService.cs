using Microsoft.AspNetCore.Http;

namespace TranscriptReview.Api.Services;

/// <summary>Validates uploaded media files before processing.</summary>
public interface IFileValidationService
{
    /// <summary>
    /// Validates an uploaded file for extension, MIME type, and size.
    /// Returns a list of validation errors. Empty list means valid.
    /// </summary>
    /// <param name="file">The uploaded form file to validate.</param>
    /// <returns>A read-only list of error messages. Empty if the file is valid.</returns>
    IReadOnlyList<string> Validate(IFormFile file);
}
