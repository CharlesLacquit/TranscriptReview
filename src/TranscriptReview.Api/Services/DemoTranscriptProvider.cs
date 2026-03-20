using System.Reflection;
using System.Text.Json;
using TranscriptReview.Api.Models;

namespace TranscriptReview.Api.Services;

/// <summary>Loads demo transcript data from an embedded JSON resource.</summary>
public sealed class DemoTranscriptProvider : IDemoTranscriptProvider
{
    private static readonly JsonSerializerOptions SnakeCaseOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    private readonly Lazy<TranscriptResult> _cached = new(() => LoadFromResource());

    /// <inheritdoc />
    public TranscriptResult GetDemoTranscript() => _cached.Value;

    private static TranscriptResult LoadFromResource()
    {
        var assembly = Assembly.GetExecutingAssembly();
        const string resourceName = "TranscriptReview.Api.Resources.demo-transcript.json";

        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException(
                $"Embedded resource '{resourceName}' not found. Ensure it is marked as an EmbeddedResource in the csproj.");

        using var reader = new StreamReader(stream);
        var json = reader.ReadToEnd();

        return JsonSerializer.Deserialize<TranscriptResult>(json, SnakeCaseOptions)
            ?? throw new InvalidOperationException("Demo transcript JSON deserialized to null.");
    }
}
