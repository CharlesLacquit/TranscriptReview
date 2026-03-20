using Polly;
using Polly.Extensions.Http;
using TranscriptReview.Api.Configuration;
using TranscriptReview.Api.Middleware;
using TranscriptReview.Api.Services;
using TranscriptReview.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Blazor Server services
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// State management
builder.Services.AddScoped<TranscriptionState>();

// Typed HttpClient for API communication
builder.Services.AddHttpClient<IApiClient, ApiClient>(client =>
{
    var baseUrl = builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5000";
    client.BaseAddress = new Uri(baseUrl);
    client.Timeout = TimeSpan.FromMinutes(12); // allow long transcription jobs
});

// When HostApi is true, this process also serves the API endpoints
// (used for single-app Azure deployment)
if (builder.Configuration.GetValue<bool>("HostApi"))
{
    builder.Services.AddControllers();

    // Configuration options (same as TranscriptReview.Api)
    builder.Services.Configure<MediaProcessingOptions>(
        builder.Configuration.GetSection(MediaProcessingOptions.SectionName));
    builder.Services.Configure<AiServiceOptions>(
        builder.Configuration.GetSection(AiServiceOptions.SectionName));

    // Application services
    builder.Services.AddScoped<IFileValidationService, FileValidationService>();
    builder.Services.AddScoped<IMediaProcessingService, MediaProcessingService>();
    builder.Services.AddTransient<ITempFileManager, TempFileManager>();
    builder.Services.AddSingleton<IDemoTranscriptProvider, DemoTranscriptProvider>();
    builder.Services.AddScoped<ITranscriptionOrchestrator, TranscriptionOrchestrator>();
    builder.Services.AddScoped<IOutputFormattingService, OutputFormattingService>();

    // HttpClient for AI service (with Polly retry)
    builder.Services.AddHttpClient<IAiServiceClient, AiServiceClient>(client =>
    {
        var opts = builder.Configuration.GetSection(AiServiceOptions.SectionName)
            .Get<AiServiceOptions>()!;
        client.BaseAddress = new Uri(opts.BaseUrl);
        client.Timeout = TimeSpan.FromSeconds(opts.TimeoutSeconds);
    })
    .AddTransientHttpErrorPolicy(p =>
        p.WaitAndRetryAsync(2, attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt))));
}

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}

app.UseStaticFiles();
app.UseAntiforgery();

// When hosting the API, register API middleware and endpoints
if (app.Configuration.GetValue<bool>("HostApi"))
{
    app.UseMiddleware<ExceptionHandlingMiddleware>();
    app.MapControllers();
}

app.MapRazorComponents<TranscriptReview.Web.App>()
    .AddInteractiveServerRenderMode();

// Health endpoint
app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "TranscriptReview.Web",
    hostApi = app.Configuration.GetValue<bool>("HostApi")
}))
.WithName("Health")
.WithTags("Health");

app.Run();
