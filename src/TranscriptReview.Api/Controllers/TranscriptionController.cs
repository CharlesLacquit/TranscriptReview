using Microsoft.AspNetCore.Mvc;
using TranscriptReview.Api.Models;
using TranscriptReview.Api.Services;

namespace TranscriptReview.Api.Controllers;

/// <summary>Handles media file upload and audio extraction for transcription jobs.</summary>
[ApiController]
[Route("api/[controller]")]
public sealed class TranscriptionController : ControllerBase
{
    private readonly IFileValidationService _fileValidationService;
    private readonly IMediaProcessingService _mediaProcessingService;
    private readonly ITempFileManager _tempFileManager;
    private readonly ILogger<TranscriptionController> _logger;

    /// <summary>Initializes a new instance of <see cref="TranscriptionController"/>.</summary>
    public TranscriptionController(
        IFileValidationService fileValidationService,
        IMediaProcessingService mediaProcessingService,
        ITempFileManager tempFileManager,
        ILogger<TranscriptionController> logger)
    {
        _fileValidationService = fileValidationService;
        _mediaProcessingService = mediaProcessingService;
        _tempFileManager = tempFileManager;
        _logger = logger;
    }

    /// <summary>
    /// Accepts a media file upload, validates it, and extracts normalized WAV audio
    /// in preparation for AI transcription (Phase 5).
    /// </summary>
    /// <param name="file">The audio or video file to transcribe.</param>
    /// <param name="request">Optional metadata: meeting title and date.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A 202 Accepted response with job status details.</returns>
    /// <response code="202">File accepted and audio extracted successfully.</response>
    /// <response code="400">Validation errors (invalid extension, MIME type, or file too large).</response>
    /// <response code="422">FFmpeg processing failed.</response>
    /// <response code="504">Processing timed out.</response>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(TranscriptionJobResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SubmitTranscriptionJob(
        IFormFile file,
        [FromForm] TranscriptionRequest request,
        CancellationToken cancellationToken)
    {
        // 1. Validate the uploaded file
        var errors = _fileValidationService.Validate(file);
        if (errors.Count > 0)
        {
            _logger.LogWarning("File validation failed for '{FileName}': {Errors}",
                file?.FileName, string.Join("; ", errors));

            ModelState.AddModelError("file", string.Join(" ", errors));
            return ValidationProblem(ModelState);
        }

        var extension = Path.GetExtension(file.FileName);
        var originalFileName = file.FileName;
        var isVideo = Validation.AllowedMediaTypes.IsVideo(extension);

        // 2. Save the upload to a temp file
        var uploadTempPath = _tempFileManager.GetTempFilePath(extension);
        string? extractedWavPath = null;

        try
        {
            _logger.LogInformation(
                "Saving uploaded file '{FileName}' ({Size} bytes) to temp path '{TempPath}'",
                originalFileName, file.Length, uploadTempPath);

            await using (var stream = file.OpenReadStream())
            await using (var dest = System.IO.File.Create(uploadTempPath))
            {
                await stream.CopyToAsync(dest, cancellationToken);
            }

            // 3. Extract audio via FFmpeg
            extractedWavPath = await _mediaProcessingService.ExtractAudioAsync(
                uploadTempPath, originalFileName, cancellationToken);
        }
        finally
        {
            // Always clean up the upload temp file
            _tempFileManager.SafeDelete(uploadTempPath);
        }

        // 4. Return 202 Accepted
        // Phase 5 will pass extractedWavPath to the AI service instead of deleting it here.
        _tempFileManager.SafeDelete(extractedWavPath);

        var response = new TranscriptionJobResponse
        {
            Status = "Accepted",
            Message = "File validated and audio extracted. AI transcription pipeline will be integrated in Phase 5.",
            FileName = originalFileName,
            AudioExtracted = isVideo,
        };

        return Accepted(response);
    }
}
