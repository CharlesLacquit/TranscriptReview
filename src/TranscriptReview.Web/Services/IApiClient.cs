namespace TranscriptReview.Web.Services;

using TranscriptReview.Web.Models;

public interface IApiClient
{
    Task<TranscriptionOutput> SubmitTranscriptionAsync(
        Stream fileStream,
        string fileName,
        string? title,
        string? meetingDate);

    Task<string> ExportMarkdownAsync(TranscriptionOutput output);
    Task<string> ExportJsonAsync(TranscriptionOutput output);
    Task<bool> CheckHealthAsync();
}
