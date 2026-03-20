# Architecture Diagrams

Visual diagrams for the TranscriptReview system. All diagrams use Mermaid syntax, which GitHub renders natively.

## High-Level Component Diagram

```mermaid
flowchart LR
    User([User]) --> Web[Blazor Server\nFrontend]
    Web --> API[.NET 8 Web API\nOrchestration]
    API --> AI[Python FastAPI\nWhisperX + pyannote]
    API --> FFmpeg[FFmpeg\nAudio Extraction]
    AI --> WhisperX[WhisperX\nTranscription]
    AI --> Pyannote[pyannote.audio\nSpeaker Diarization]
```

The user interacts only with the Blazor frontend. The .NET API handles all orchestration logic: file validation, audio extraction via FFmpeg, and communication with the Python AI service. The Python service is stateless and focused on ML inference.

## Data Flow (Sequence Diagram)

```mermaid
sequenceDiagram
    participant U as User
    participant W as Blazor Web
    participant A as .NET API
    participant F as FFmpeg
    participant P as Python AI

    U->>W: Upload recording
    W->>A: POST /api/transcription (multipart)
    A->>A: Validate file (extension, MIME, size)
    alt Video file
        A->>F: Extract audio to WAV
        F-->>A: WAV file path
    end
    alt Demo mode
        A->>A: Load embedded demo transcript
    else Live mode
        A->>P: POST /transcribe (audio file)
        P->>P: WhisperX transcription
        P->>P: pyannote speaker diarization
        P->>P: Merge segments with speaker labels
        P-->>A: TranscriptResult JSON
    end
    A->>A: Build speaker summaries
    A->>A: Detect section breaks (silence gaps)
    A->>A: Format TranscriptionOutput
    A-->>W: TranscriptionOutput JSON
    W-->>U: Display draft transcript
    opt Export
        U->>W: Request Markdown or JSON export
        W->>A: POST /api/transcription/export/{format}
        A-->>W: File download
        W-->>U: Download file
    end
```

## Local Development (Docker Compose)

```mermaid
flowchart TB
    subgraph host["Host Machine"]
        subgraph dc["Docker Compose"]
            Web["TranscriptReview.Web\nBlazor Server\n:5001"]
            API["TranscriptReview.Api\n.NET 8 Web API\n:5000"]
            AI["ai-service\nPython FastAPI\n:8000"]
        end
    end

    Browser([Browser]) -->|"http://localhost:5001"| Web
    Dev([Developer]) -->|"http://localhost:5000/swagger"| API
    Web -->|"http://api:5000"| API
    API -->|"http://ai-service:8000"| AI
```

All three services run in separate containers. Docker Compose handles networking -- services reference each other by container name. The frontend calls `http://api:5000`, the API calls `http://ai-service:8000`. Ports 5000, 5001, and 8000 are mapped to the host for direct access.

## Azure Demo Deployment

```mermaid
flowchart TB
    subgraph azure["Azure"]
        subgraph appservice["App Service (F1 Free Tier)"]
            Combined["Blazor Server + .NET API\nHostApi=true | DemoMode=true"]
        end
        subgraph aci["Container Instance (Optional)"]
            AI["Python AI Service\nWhisperX + pyannote"]
        end
    end

    Internet([Internet]) -->|"HTTPS"| Combined
    Combined -.->|"HTTP (when enabled)"| AI
```

For the demo, the Blazor frontend and .NET API are combined into a single process using the `HostApi=true` configuration flag. Demo mode returns pre-computed sample output without requiring the Python AI service.

For temporary live demonstrations, the AI service can be deployed to an Azure Container Instance and connected by setting `AiService__BaseUrl` to the ACI's public IP. The ACI is stopped when not in use to avoid costs.
