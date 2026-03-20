using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using TranscriptReview.Api.Configuration;
using TranscriptReview.Api.Models;
using TranscriptReview.Api.Services;
using Xunit;

namespace TranscriptReview.Api.Tests.Services;

/// <summary>Unit tests for <see cref="TranscriptionOrchestrator"/>.</summary>
public class TranscriptionOrchestratorTests
{
    private readonly Mock<IAiServiceClient> _aiClientMock;
    private readonly Mock<IDemoTranscriptProvider> _demoProviderMock;
    private readonly Mock<IOutputFormattingService> _formatterMock;
    private readonly Mock<ILogger<TranscriptionOrchestrator>> _loggerMock;

    private static readonly TranscriptResult DemoResult = new(
        Segments: new List<TranscriptSegment>
        {
            new(10.0, 20.0, "Demo segment one.", "Speaker 1"),
            new(25.0, 35.0, "Demo segment two.", "Speaker 2")
        },
        Duration: 120.0,
        SpeakerCount: 2,
        Mode: "demo",
        Language: "en"
    );

    private static readonly TranscriptResult LiveResult = new(
        Segments: new List<TranscriptSegment>
        {
            new(5.0, 15.0, "Live segment one.", "Speaker 1")
        },
        Duration: 60.0,
        SpeakerCount: 1,
        Mode: "live",
        Language: "en"
    );

    private static readonly TranscriptionOutput StubOutput = new()
    {
        Mode = "test",
        Title = "Test",
        MeetingDate = "Not specified",
        Duration = "2 minutes",
        SpeakerCount = 1,
        GeneratedAt = "March 20, 2026",
        Language = "en",
        SpeakerSummaries = new List<SpeakerSummary>(),
        Sections = new List<TranscriptSection>(),
        Segments = new List<TranscriptSegment>(),
        Disclaimer = "Test disclaimer"
    };

    public TranscriptionOrchestratorTests()
    {
        _aiClientMock = new Mock<IAiServiceClient>();
        _demoProviderMock = new Mock<IDemoTranscriptProvider>();
        _formatterMock = new Mock<IOutputFormattingService>();
        _loggerMock = new Mock<ILogger<TranscriptionOrchestrator>>();

        _demoProviderMock.Setup(p => p.GetDemoTranscript()).Returns(DemoResult);
        _aiClientMock.Setup(c => c.TranscribeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(LiveResult);
        _formatterMock.Setup(f => f.Format(It.IsAny<TranscriptResult>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>()))
            .Returns(StubOutput);
    }

    private TranscriptionOrchestrator CreateOrchestrator(bool demoMode, bool allowFallback)
    {
        var options = Options.Create(new AiServiceOptions
        {
            DemoMode = demoMode,
            AllowFallbackOnFailure = allowFallback,
            BaseUrl = "http://localhost:8000",
            TimeoutSeconds = 60
        });

        return new TranscriptionOrchestrator(
            options, _aiClientMock.Object, _demoProviderMock.Object,
            _formatterMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task ProcessAsync_DemoMode_ReturnsDemoOutput_WithoutCallingAiService()
    {
        var orchestrator = CreateOrchestrator(demoMode: true, allowFallback: false);

        var result = await orchestrator.ProcessAsync("test.wav", "Title", "2026-01-01");

        Assert.NotNull(result);
        _aiClientMock.Verify(
            c => c.TranscribeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _demoProviderMock.Verify(p => p.GetDemoTranscript(), Times.Once);
        _formatterMock.Verify(f => f.Format(DemoResult, "demo", "Title", "2026-01-01"), Times.Once);
    }

    [Fact]
    public async Task ProcessAsync_LiveMode_CallsAiService()
    {
        var orchestrator = CreateOrchestrator(demoMode: false, allowFallback: false);

        var result = await orchestrator.ProcessAsync("test.wav", "Title", null);

        Assert.NotNull(result);
        _aiClientMock.Verify(
            c => c.TranscribeAsync("test.wav", It.IsAny<CancellationToken>()),
            Times.Once);
        _formatterMock.Verify(f => f.Format(LiveResult, "live", "Title", null), Times.Once);
    }

    [Fact]
    public async Task ProcessAsync_AiUnavailable_FallbackEnabled_ReturnsFallbackOutput()
    {
        _aiClientMock.Setup(c => c.TranscribeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Connection refused"));

        var orchestrator = CreateOrchestrator(demoMode: false, allowFallback: true);

        var result = await orchestrator.ProcessAsync("test.wav", null, null);

        Assert.NotNull(result);
        _demoProviderMock.Verify(p => p.GetDemoTranscript(), Times.Once);
        _formatterMock.Verify(f => f.Format(DemoResult, "fallback", null, null), Times.Once);
    }

    [Fact]
    public async Task ProcessAsync_AiUnavailable_FallbackDisabled_ThrowsAiServiceUnavailableException()
    {
        _aiClientMock.Setup(c => c.TranscribeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Connection refused"));

        var orchestrator = CreateOrchestrator(demoMode: false, allowFallback: false);

        await Assert.ThrowsAsync<AiServiceUnavailableException>(
            () => orchestrator.ProcessAsync("test.wav", null, null));
    }

    [Fact]
    public async Task ProcessAsync_DemoMode_IgnoresFallbackSetting()
    {
        var orchestrator = CreateOrchestrator(demoMode: true, allowFallback: false);

        var result = await orchestrator.ProcessAsync("test.wav", null, null);

        Assert.NotNull(result);
        _aiClientMock.Verify(
            c => c.TranscribeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _demoProviderMock.Verify(p => p.GetDemoTranscript(), Times.Once);
        _formatterMock.Verify(f => f.Format(DemoResult, "demo", null, null), Times.Once);
    }
}
