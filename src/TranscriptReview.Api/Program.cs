using Microsoft.Extensions.Http;
using Microsoft.OpenApi.Models;
using Polly;
using Polly.Extensions.Http;
using TranscriptReview.Api.Configuration;
using TranscriptReview.Api.Middleware;
using TranscriptReview.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Controllers + OpenAPI/Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "TranscriptReview API",
        Version = "v1",
        Description = "AI-assisted draft transcript and meeting minutes generator."
    });
});

// CORS — origins configured in appsettings
var allowedOrigins = builder.Configuration.GetValue<string>("AllowedOrigins") ?? string.Empty;
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(allowedOrigins.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Logging — use the default .NET structured logging pipeline
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// Configuration options
builder.Services.Configure<MediaProcessingOptions>(
    builder.Configuration.GetSection(MediaProcessingOptions.SectionName));
builder.Services.Configure<AiServiceOptions>(
    builder.Configuration.GetSection(AiServiceOptions.SectionName));

// Application services
builder.Services.AddScoped<IFileValidationService, FileValidationService>();
builder.Services.AddScoped<IMediaProcessingService, MediaProcessingService>();
builder.Services.AddTransient<ITempFileManager, TempFileManager>();

// HttpClient for AI service with Polly retry
builder.Services.AddHttpClient<IAiServiceClient, AiServiceClient>(client =>
{
    var opts = builder.Configuration.GetSection(AiServiceOptions.SectionName).Get<AiServiceOptions>()!;
    client.BaseAddress = new Uri(opts.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(opts.TimeoutSeconds);
})
.AddTransientHttpErrorPolicy(p => p.WaitAndRetryAsync(2, attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt))));

builder.Services.AddSingleton<IDemoTranscriptProvider, DemoTranscriptProvider>();
builder.Services.AddScoped<ITranscriptionOrchestrator, TranscriptionOrchestrator>();
builder.Services.AddScoped<IOutputFormattingService, OutputFormattingService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Global exception handling — must be before UseCors
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseCors();
app.MapControllers();

// Health endpoint
app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "TranscriptReview.Api",
    timestamp = DateTime.UtcNow
}))
.WithName("Health")
.WithTags("Health");

app.Run();
