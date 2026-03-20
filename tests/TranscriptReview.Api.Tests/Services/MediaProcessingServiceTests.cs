using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using TranscriptReview.Api.Configuration;
using TranscriptReview.Api.Services;
using Xunit;

namespace TranscriptReview.Api.Tests.Services;

/// <summary>Unit tests for <see cref="MediaProcessingService"/>.</summary>
public sealed class MediaProcessingServiceTests
{
    // ---------------------------------------------------------------------------
    // Testable subclass that intercepts process execution
    // ---------------------------------------------------------------------------

    /// <summary>
    /// Subclass that replaces the real FFmpeg call with a controllable stub,
    /// and captures the arguments passed to it.
    /// </summary>
    private sealed class TestableMediaProcessingService : MediaProcessingService
    {
        private readonly int _exitCode;
        private readonly string _stderr;

        public IReadOnlyList<string>? CapturedArguments { get; private set; }

        public TestableMediaProcessingService(
            IOptions<MediaProcessingOptions> options,
            ITempFileManager tempFileManager,
            int exitCode = 0,
            string stderr = "")
            : base(options, tempFileManager, NullLogger<MediaProcessingService>.Instance)
        {
            _exitCode = exitCode;
            _stderr = stderr;
        }

        protected override Task<(int ExitCode, string Stderr)> RunProcessAsync(
            string executable,
            IReadOnlyList<string> arguments,
            CancellationToken cancellationToken)
        {
            CapturedArguments = arguments;
            return Task.FromResult((_exitCode, _stderr));
        }
    }

    // ---------------------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------------------

    private static IOptions<MediaProcessingOptions> DefaultOptions() =>
        Options.Create(new MediaProcessingOptions());

    private static Mock<ITempFileManager> CreateTempFileManagerMock()
    {
        var mock = new Mock<ITempFileManager>();
        mock.Setup(m => m.GetTempFilePath(".wav"))
            .Returns(() => Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid():N}.wav"));
        return mock;
    }

    // ---------------------------------------------------------------------------
    // Tests
    // ---------------------------------------------------------------------------

    [Fact]
    public async Task ExtractAudio_OutputPath_HasWavExtension()
    {
        var tempMock = CreateTempFileManagerMock();
        var svc = new TestableMediaProcessingService(DefaultOptions(), tempMock.Object);

        var result = await svc.ExtractAudioAsync(
            "/tmp/input.mp3", "recording.mp3", CancellationToken.None);

        Assert.EndsWith(".wav", result, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ExtractAudio_NonZeroExitCode_ThrowsInvalidOperationException()
    {
        var tempMock = CreateTempFileManagerMock();
        var svc = new TestableMediaProcessingService(
            DefaultOptions(), tempMock.Object,
            exitCode: 1, stderr: "ffmpeg error: codec not found");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.ExtractAudioAsync("/tmp/input.mp4", "video.mp4", CancellationToken.None));
    }

    [Fact]
    public async Task ExtractAudio_VideoFile_ArgumentsIncludeVnFlag()
    {
        var tempMock = CreateTempFileManagerMock();
        var svc = new TestableMediaProcessingService(DefaultOptions(), tempMock.Object);

        await svc.ExtractAudioAsync("/tmp/input.mp4", "meeting.mp4", CancellationToken.None);

        Assert.NotNull(svc.CapturedArguments);
        Assert.Contains("-vn", svc.CapturedArguments);
    }

    [Fact]
    public async Task ExtractAudio_AudioFile_ArgumentsDoNotIncludeVnFlag()
    {
        var tempMock = CreateTempFileManagerMock();
        var svc = new TestableMediaProcessingService(DefaultOptions(), tempMock.Object);

        await svc.ExtractAudioAsync("/tmp/input.mp3", "recording.mp3", CancellationToken.None);

        Assert.NotNull(svc.CapturedArguments);
        Assert.DoesNotContain("-vn", svc.CapturedArguments);
    }
}
