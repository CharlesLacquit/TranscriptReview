namespace TranscriptReview.Web.Services;

using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using TranscriptReview.Web.Models;

public class ApiClient : IApiClient
{
    private readonly HttpClient _http;

    public ApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<TranscriptionOutput> SubmitTranscriptionAsync(
        Stream fileStream,
        string fileName,
        string? title,
        string? meetingDate)
    {
        using var content = new MultipartFormDataContent();

        var fileContent = new StreamContent(fileStream);
        content.Add(fileContent, "file", fileName);

        if (!string.IsNullOrWhiteSpace(title))
        {
            content.Add(new StringContent(title, Encoding.UTF8), "title");
        }

        if (!string.IsNullOrWhiteSpace(meetingDate))
        {
            content.Add(new StringContent(meetingDate, Encoding.UTF8), "date");
        }

        var response = await _http.PostAsync("/api/transcription", content);

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException(
                $"API returned {(int)response.StatusCode}: {errorBody}");
        }

        var output = await response.Content.ReadFromJsonAsync<TranscriptionOutput>();
        return output ?? throw new InvalidOperationException("API returned null response.");
    }

    public async Task<string> ExportMarkdownAsync(TranscriptionOutput output)
    {
        var json = JsonSerializer.Serialize(output);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _http.PostAsync("/api/transcription/export/markdown", content);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync();
    }

    public async Task<string> ExportJsonAsync(TranscriptionOutput output)
    {
        var json = JsonSerializer.Serialize(output);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _http.PostAsync("/api/transcription/export/json", content);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync();
    }

    public async Task<bool> CheckHealthAsync()
    {
        try
        {
            var response = await _http.GetAsync("/health");
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
}
