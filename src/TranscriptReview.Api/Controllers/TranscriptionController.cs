using Microsoft.AspNetCore.Mvc;
using TranscriptReview.Api.Models;
using TranscriptReview.Api.Services;

namespace TranscriptReview.Api.Controllers;

/// <summary>
/// Handles media file upload, AI transcription orchestration, and export of
/// formatted transcripts in Markdown and JSON formats.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class TranscriptionController : ControllerBase
{
    private readonly IFileValidationService _fileValidationService;
    private readonly IMediaProcessingService _mediaProcessingService;
    private readonly ITempFileManager _tempFileManager;
    private readonly ITranscriptionOrchestrator _orchestrator;
    private readonly IOutputFormattingService _outputFormattingService;
    private readonly ILogger<TranscriptionController> _logger;

    /// <summary>Initializes a new instance of <see cref="TranscriptionController"/>.</summary>
    public TranscriptionController(
        IFileValidationService fileValidationService,
        IMediaProcessingService mediaProcessingService,
        ITempFileManager tempFileManager,
        ITranscriptionOrchestrator orchestrator,
        IOutputFormattingService outputFormattingService,
        ILogger<TranscriptionController> logger)
    {
        _fileValidationService = fileValidationService;
        _mediaProcessingService = mediaProcessingService;
        _tempFileManager = tempFileManager;
        _orchestrator = orchestrator;
        _outputFormattingService = outputFormattingService;
        _logger = logger;
    }

    /// <summary>
    /// Accepts a media file upload, validates it, extracts audio, and runs AI transcription.
    /// Returns the complete transcription output including metadata, speaker summaries, and sections.
    /// </summary>
    /// <param name="file">The audio or video file to transcribe.</param>
    /// <param name="request">Optional metadata: meeting title and date.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The formatted transcription output.</returns>
    /// <response code="200">Transcription completed successfully.</response>
    /// <response code="400">Validation errors (invalid extension, MIME type, or file too large).</response>
    /// <response code="422">FFmpeg processing failed.</response>
    /// <response code="503">AI service unavailable and fallback is disabled.</response>
    /// <response code="504">Processing timed out.</response>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(TranscriptionOutput), StatusCodes.Status200OK)]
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

            // 4. Run transcription orchestration (demo, live, or fallback)
            var output = await _orchestrator.ProcessAsync(
                extractedWavPath, request.Title, request.Date, cancellationToken);

            return Ok(output);
        }
        finally
        {
            // Always clean up temp files
            _tempFileManager.SafeDelete(uploadTempPath);
            _tempFileManager.SafeDelete(extractedWavPath);
        }
    }

    /// <summary>
    /// Exports the provided transcription output as a Markdown file download.
    /// </summary>
    /// <param name="output">The transcription output to export.</param>
    /// <returns>A Markdown file as an attachment.</returns>
    /// <response code="200">Markdown file generated successfully.</response>
    [HttpPost("export/markdown")]
    [Consumes("application/json")]
    [Produces("text/markdown")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    public IActionResult ExportMarkdown([FromBody] TranscriptionOutput output)
    {
        var markdown = _outputFormattingService.ToMarkdown(output);
        var bytes = System.Text.Encoding.UTF8.GetBytes(markdown);

        return File(bytes, "text/markdown", "transcript.md");
    }

    /// <summary>
    /// Exports the provided transcription output as a formatted JSON file download.
    /// </summary>
    /// <param name="output">The transcription output to export.</param>
    /// <returns>A JSON file as an attachment.</returns>
    /// <response code="200">JSON file generated successfully.</response>
    [HttpPost("export/json")]
    [Consumes("application/json")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    public IActionResult ExportJson([FromBody] TranscriptionOutput output)
    {
        var json = _outputFormattingService.ToJson(output);
        var bytes = System.Text.Encoding.UTF8.GetBytes(json);

        return File(bytes, "application/json", "transcript.json");
    }
}
