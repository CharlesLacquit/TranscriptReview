using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TranscriptReview.Api.Configuration;
using TranscriptReview.Api.Services;
using Xunit;

namespace TranscriptReview.Api.Tests.Validation;

/// <summary>Unit tests for <see cref="FileValidationService"/>.</summary>
public sealed class FileValidationServiceTests
{
    private static FileValidationService CreateService(long maxFileSizeMb = 2048)
    {
        var options = Options.Create(new MediaProcessingOptions { MaxFileSizeMb = maxFileSizeMb });
        return new FileValidationService(options, NullLogger<FileValidationService>.Instance);
    }

    private static IFormFile CreateFormFile(
        string fileName,
        string contentType,
        long length,
        byte[]? content = null)
    {
        content ??= new byte[length > 0 ? (int)Math.Min(length, 8) : 0];
        var stream = new MemoryStream(content) { Position = 0 };
        return new FormFile(stream, 0, length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType,
        };
    }

    [Fact]
    public void Validate_ValidMp3_ReturnsNoErrors()
    {
        var svc = CreateService();
        var file = CreateFormFile("recording.mp3", "audio/mpeg", 1024);

        var errors = svc.Validate(file);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_ValidMp4_ReturnsNoErrors()
    {
        var svc = CreateService();
        var file = CreateFormFile("meeting.mp4", "video/mp4", 2048);

        var errors = svc.Validate(file);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_EmptyFile_ReturnsError()
    {
        var svc = CreateService();
        var file = CreateFormFile("empty.mp3", "audio/mpeg", 0);

        var errors = svc.Validate(file);

        Assert.NotEmpty(errors);
        Assert.Contains(errors, e => e.Contains("null or empty", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Validate_InvalidExtension_ReturnsError()
    {
        var svc = CreateService();
        var file = CreateFormFile("malware.exe", "application/octet-stream", 512);

        var errors = svc.Validate(file);

        Assert.NotEmpty(errors);
        Assert.Contains(errors, e => e.Contains(".exe", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Validate_FileTooLarge_ReturnsError()
    {
        // Set max to 1 MB, provide a 2 MB file
        var svc = CreateService(maxFileSizeMb: 1);
        var twoMegabytes = 2L * 1024 * 1024;
        var file = CreateFormFile("big.mp3", "audio/mpeg", twoMegabytes);

        var errors = svc.Validate(file);

        Assert.NotEmpty(errors);
        Assert.Contains(errors, e => e.Contains("exceeds", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Validate_MismatchedContentType_ReturnsError()
    {
        var svc = CreateService();
        // .mp3 file but claiming to be video/mp4
        var file = CreateFormFile("audio.mp3", "video/mp4", 1024);

        var errors = svc.Validate(file);

        Assert.NotEmpty(errors);
        Assert.Contains(errors, e => e.Contains("video/mp4", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Validate_OctetStream_DoesNotReturnMimeError()
    {
        var svc = CreateService();
        // Generic binary upload — MIME check should be skipped, file should be valid
        var file = CreateFormFile("recording.wav", "application/octet-stream", 1024);

        var errors = svc.Validate(file);

        Assert.Empty(errors);
    }
}
