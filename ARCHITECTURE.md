# Architecture

Technical architecture documentation for TranscriptReview, including design decisions, security considerations, and deployment models.

## System Overview

TranscriptReview is a three-service application that processes audio and video recordings into structured draft transcripts. The architecture separates concerns into a Blazor Server frontend for user interaction, a .NET 8 Web API for orchestration and business logic, and a Python FastAPI service for ML-intensive transcription and speaker diarization.

This separation exists because the AI tools (WhisperX, pyannote.audio) are Python-only, while the orchestration, file handling, and export logic benefit from .NET's enterprise patterns. Each service runs in its own Docker container and communicates over HTTP.

## Architecture Diagram

```mermaid
sequenceDiagram
    participant U as User
    participant W as Blazor Web
    participant A as .NET API
    participant P as Python AI
    participant F as FFmpeg

    U->>W: Upload recording
    W->>A: POST /api/transcription
    A->>A: Validate file
    A->>F: Extract audio (if video)
    A->>P: POST /transcribe
    P->>P: WhisperX transcription
    P->>P: pyannote diarization
    P->>P: Merge segments + speakers
    P-->>A: TranscriptResult JSON
    A->>A: Format output
    A-->>W: TranscriptionOutput JSON
    W-->>U: Display draft transcript
```

## Component Details

### Blazor Server Frontend (`TranscriptReview.Web`)

Handles file upload, displays formatted transcript output, and provides Markdown/JSON export downloads. Uses a typed `ApiClient` to communicate with the backend. Manages UI state via a scoped `TranscriptionState` service.

When deployed to Azure as a single app (`HostApi=true`), this project conditionally registers the API controllers and services in-process, eliminating the need for a separate API container.

### .NET Web API (`TranscriptReview.Api`)

Orchestrates the transcription pipeline: file validation, FFmpeg audio extraction, AI service communication, output formatting, and export generation. Key services:

- **FileValidationService** -- validates file extension, MIME type, and size
- **MediaProcessingService** -- extracts audio from video files via FFmpeg
- **TranscriptionOrchestrator** -- coordinates demo mode, live AI, and fallback behavior
- **OutputFormattingService** -- builds structured output with speaker summaries, sections, and export formats
- **AiServiceClient** -- typed HTTP client with Polly retry policies
- **DemoTranscriptProvider** -- loads embedded demo transcript JSON
- **TempFileManager** -- handles temp file lifecycle and cleanup

### Python AI Service (`ai-service`)

Performs the ML workloads using lazy-loaded model singletons:

- **TranscriptionService** -- WhisperX with CTranslate2 backend for speech-to-text
- **DiarizationService** -- pyannote.audio for speaker identification (requires HuggingFace token)
- **Merge logic** -- aligns WhisperX word-level timestamps with pyannote speaker turns

## Architecture Decision Records

### ADR-001: .NET + Python Microservice Architecture

**Context.** The core AI tools (WhisperX, pyannote.audio) are Python-only libraries. The application also needs enterprise-grade file handling, structured API design, and a web frontend -- areas where .NET excels.

**Decision.** Separate the Python AI workload into its own service behind a REST API, orchestrated by a .NET Web API. The Blazor frontend communicates only with the .NET API.

**Consequences.** Clean separation of concerns -- the Python service is stateless and focused purely on ML inference. Each service can be scaled, deployed, and versioned independently. The .NET ecosystem handles file validation, configuration, middleware, and export formatting. The tradeoff is an additional network hop and a second container, but this is justified by the fundamentally different runtime requirements.

### ADR-002: WhisperX over Standard Whisper

**Context.** The application needs speech-to-text with accurate timestamps suitable for aligning with speaker diarization in meeting transcripts.

**Decision.** Use WhisperX instead of OpenAI's standard Whisper implementation.

**Consequences.** WhisperX provides word-level timestamp alignment through forced alignment (wav2vec2), which is essential for accurate speaker attribution. It also uses CTranslate2 for faster batch inference, making it more practical for long-form audio. The tradeoff is additional dependencies (faster-whisper, CTranslate2, alignment models), but the accuracy improvement for meeting transcription is significant.

### ADR-003: Blazor Server

**Context.** The project needs a web frontend. The team's primary language is C#, and the application involves long-running server operations (file upload, transcription processing).

**Decision.** Use Blazor Server rather than Blazor WebAssembly or a JavaScript framework.

**Consequences.** Full C# stack from frontend to AI orchestration. Server-side rendering avoids shipping ML-related logic to the browser. Real-time UI updates during processing are straightforward via SignalR (built into Blazor Server). The tradeoff is a persistent WebSocket connection per user, which limits horizontal scaling compared to a static SPA -- but this is acceptable for an institutional tool with a bounded user base.

### ADR-004: Lean Azure Deployment with Demo Mode

**Context.** The application needs a live URL to demonstrate Azure awareness in a portfolio context, without incurring ongoing infrastructure costs.

**Decision.** Deploy to Azure App Service on the F1 free tier with demo mode enabled. The Blazor frontend and API run as a single combined process. The Python AI service is not deployed for the demo but can be optionally added via Azure Container Instances for temporary live demonstrations.

**Consequences.** Zero baseline cost. The live URL demonstrates Azure App Service, deployment scripting, and configuration management. The combined hosting mode (`HostApi=true`) avoids the need for inter-container networking on the free tier. The tradeoff is that the demo does not exercise the real AI pipeline, but this is documented and intentional.

### ADR-005: Separate Demo Mode from Fallback Behavior

**Context.** The application needs to handle two distinct scenarios: (1) intentional demo mode for showcasing the application without AI infrastructure, and (2) graceful degradation when the AI service is temporarily unreachable during development.

**Decision.** Use two independent configuration flags: `DemoMode` (explicit, returns sample output) and `AllowFallbackOnFailure` (implicit, catches AI service errors and falls back to sample output).

**Consequences.** Clear operational semantics. In production, `DemoMode=false` and `AllowFallbackOnFailure=false` ensures that an AI service outage surfaces as an error rather than silently substituting sample data. In development, `AllowFallbackOnFailure=true` allows working on the frontend without running the AI service. This distinction reflects the difference between "we chose not to connect" and "something is broken."

### ADR-006: AI-Generated Draft Requires Human Review

**Context.** AI transcription and speaker diarization are not 100% accurate. In institutional contexts (school boards, municipal councils, courts), meeting records carry legal and procedural weight.

**Decision.** Frame all output explicitly as "AI-Generated Draft -- Requires Human Review." Include a disclaimer in the UI, all export formats, and the output data model itself.

**Consequences.** Responsible AI positioning appropriate for government and institutional use. Prevents over-reliance on automated output. The disclaimer text is a constant in `OutputFormattingService` and is included in every Markdown and JSON export, making it impossible to accidentally distribute output without the qualification.

### ADR-007: No Database Required for MVP

**Context.** The MVP processes files synchronously and returns results immediately. There is no job queue, no user accounts, and no need to retrieve past results.

**Decision.** No database for the MVP. Files are processed in-memory with temporary disk storage during processing. Persistence is documented as a future enhancement.

**Consequences.** Dramatically simpler deployment -- no connection strings, no migrations, no database container. Reduces the attack surface by eliminating stored data. The tradeoff is no job history and no persistence across sessions, which is acceptable for the MVP scope.

### ADR-008: Authentication Deferred to Platform-Managed Azure Option

**Context.** Enterprise applications need authentication, but building custom auth (registration, login, password reset, token management) is expensive, error-prone, and outside the core problem domain.

**Decision.** Defer authentication to Azure App Service built-in authentication with Microsoft Entra ID. No custom login or registration code in the application.

**Consequences.** Zero authentication code in the application. Azure handles token validation, session management, and identity provider integration at the platform level. Enabling it requires only Azure Portal configuration or a single CLI command. For production, the next step would be claims-based authorization to control access to specific features, but the authentication mechanism itself is already solved.

## Security and Privacy Considerations

### Implemented

- **File validation**: Extension allowlist, MIME type verification, configurable size limit (default 2 GB)
- **FFmpeg command injection prevention**: Uses `ArgumentList` (array-based arguments), never shell interpolation
- **Temp file cleanup**: `TempFileManager` with `SafeDelete` in `finally` blocks ensures cleanup even on exceptions
- **No secrets in source control**: All sensitive values (HF_TOKEN, connection strings) are in `.env` / environment variables, with `.env.example` as a template
- **CORS configuration**: Explicit origin allowlist, not wildcard in the .NET API
- **AI disclaimer**: All output includes a machine-generated draft disclaimer

### Production Considerations (Documented, Not Implemented)

These are appropriate next steps for a production deployment:

- Role-based authorization via Microsoft Entra claims
- Data retention controls with configurable auto-deletion
- Encrypted storage for recordings (Azure Blob Storage with SSE)
- Audit logging for file uploads and transcript generation
- Ownership-based access controls (users see only their own transcripts)
- HTTPS enforcement at the application level (currently platform-managed)
- Rate limiting on upload endpoints
- File scanning / malware detection on uploaded media

## Deployment Architectures

### Local Development (Docker Compose)

```mermaid
flowchart TB
    subgraph Docker Compose
        Web["Blazor Server\n:5001"]
        API[".NET API\n:5000"]
        AI["Python FastAPI\n:8000"]
    end
    User([Browser]) --> Web
    Web --> API
    API --> AI
```

Three separate containers, each with its own port mapping. The API calls the AI service by Docker Compose service name (`http://ai-service:8000`). Swagger UI is available at `http://localhost:5000/swagger` in development.

### Azure Demo (Single App Service)

```mermaid
flowchart TB
    subgraph Azure App Service F1
        Combined["Blazor Server + .NET API\nHostApi=true\nDemoMode=true"]
    end
    User([Browser]) --> Combined
    Combined -. "optional" .-> ACI["Azure Container Instance\nPython AI Service"]
```

The Blazor frontend and .NET API run as a single process on the free tier. Demo mode returns pre-computed output. For temporary live demonstrations, the Python AI service can be deployed to an Azure Container Instance (~$0.05/hour) and connected by updating the `AiService__BaseUrl` setting.

## Future Enhancements

Documented for planning purposes; none are implemented in the current MVP.

- **SQL Server persistence** for job history and transcript retrieval
- **Azure Blob Storage** for recording files with lifecycle management
- **HTML export format** for styled, printable output
- **Real-time progress updates** via SignalR during long transcriptions
- **Summary and action-item extraction** using LLM post-processing
- **CUDA/GPU acceleration** for faster transcription (NVIDIA container runtime)
- **Role-based authorization** with Microsoft Entra claims
- **Application telemetry** with Application Insights
