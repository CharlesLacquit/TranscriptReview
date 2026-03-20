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

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<TranscriptReview.Web.App>()
    .AddInteractiveServerRenderMode();

// Health endpoint
app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "TranscriptReview.Web"
}))
.WithName("Health")
.WithTags("Health");

app.Run();
