var builder = WebApplication.CreateBuilder(args);

// Blazor Server services
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// HttpClient pointing to the .NET API
var apiBaseUrl = builder.Configuration.GetValue<string>("ApiBaseUrl") ?? "http://localhost:5000";
builder.Services.AddHttpClient("ApiClient", client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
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
