using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Options;
using TranscriptReview.Api.Configuration;
using TranscriptReview.Api.Validation;

namespace TranscriptReview.Api.Services;

/// <summary>Default implementation of <see cref="IMediaProcessingService"/> using FFmpeg.</summary>
public class MediaProcessingService : IMediaProcessingService
{
    private const int FfmpegTimeoutMs = 10 * 60 * 1000; // 10 minutes
    private const int MaxStderrChars = 500;

    private readonly MediaProcessingOptions _options;
    private readonly ITempFileManager _tempFileManager;
    private readonly ILogger<MediaProcessingService> _logger;

    /// <summary>Initializes a new instance of <see cref="MediaProcessingService"/>.</summary>
    public MediaProcessingService(
        IOptions<MediaProcessingOptions> options,
        ITempFileManager tempFileManager,
        ILogger<MediaProcessingService> logger)
    {
        _options = options.Value;
        _tempFileManager = tempFileManager;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<string> ExtractAudioAsync(
        string inputPath,
        string originalFileName,
        CancellationToken cancellationToken = default)
    {
        var extension = Path.GetExtension(originalFileName);
        var isVideo = AllowedMediaTypes.IsVideo(extension);
        var outputPath = _tempFileManager.GetTempFilePath(".wav");

        _logger.LogInformation(
            "Starting FFmpeg audio extraction. Input: '{Input}', IsVideo: {IsVideo}, Output: '{Output}'",
            inputPath, isVideo, outputPath);

        var arguments = BuildArguments(inputPath, outputPath, isVideo);
        var (exitCode, stderr) = await RunProcessAsync(_options.FfmpegPath, arguments, cancellationToken);

        _logger.LogInformation("FFmpeg exited with code {ExitCode}", exitCode);

        if (exitCode != 0)
        {
            var truncatedStderr = stderr.Length > MaxStderrChars
                ? stderr[..MaxStderrChars]
                : stderr;

            throw new InvalidOperationException(
                $"FFmpeg failed with exit code {exitCode}. Stderr: {truncatedStderr}");
        }

        return outputPath;
    }

    /// <summary>
    /// Builds the FFmpeg argument list for the given input/output paths and media type.
    /// </summary>
    protected virtual IReadOnlyList<string> BuildArguments(string inputPath, string outputPath, bool isVideo)
    {
        var args = new List<string> { "-i", inputPath };

        if (isVideo)
            args.Add("-vn"); // Strip video stream

        args.AddRange(new[]
        {
            "-acodec", "pcm_s16le",
            "-ar", "16000",
            "-ac", "1",
            outputPath,
            "-y"
        });

        return args;
    }

    /// <summary>
    /// Runs the FFmpeg process and returns the exit code and stderr output.
    /// Override in tests to avoid spawning a real process.
    /// </summary>
    protected virtual async Task<(int ExitCode, string Stderr)> RunProcessAsync(
        string executable,
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken)
    {
        var psi = new ProcessStartInfo
        {
            FileName = executable,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };

        foreach (var arg in arguments)
            psi.ArgumentList.Add(arg);

        using var process = new Process { StartInfo = psi };

        var stderrBuilder = new StringBuilder();
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is not null)
            {
                _logger.LogDebug("FFmpeg: {Line}", e.Data);
                stderrBuilder.AppendLine(e.Data);
            }
        };

        process.Start();
        process.BeginErrorReadLine();

        // Read stdout to prevent buffer deadlock (FFmpeg writes mostly to stderr)
        _ = process.StandardOutput.ReadToEndAsync(cancellationToken);

        var finished = process.WaitForExit(FfmpegTimeoutMs);

        if (!finished)
        {
            try { process.Kill(entireProcessTree: true); } catch { /* best effort */ }
            throw new TimeoutException(
                $"FFmpeg did not complete within the {FfmpegTimeoutMs / 1000} second timeout.");
        }

        // Ensure async reads are flushed before reading the builder
        await Task.Yield();

        return (process.ExitCode, stderrBuilder.ToString());
    }
}
