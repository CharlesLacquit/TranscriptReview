# Transcript Review

> AI-assisted draft transcript and meeting minutes generator for formal proceedings.

Transcript Review processes audio and video recordings of meetings, hearings, and formal proceedings to produce structured draft transcripts with speaker identification, timestamps, and section breaks. It combines WhisperX for speech-to-text with pyannote.audio for speaker diarization, orchestrated through a .NET backend with a Blazor Server frontend. All output is explicitly framed as a draft requiring human review.

## Live Demo

**[https://transcript-review-demo.azurewebsites.net](https://transcript-review-demo.azurewebsites.net)**

The demo runs on Azure App Service (free tier) with pre-computed sample output. Run locally with Docker Compose for the full AI transcription pipeline.

## Architecture

```mermaid
flowchart LR
    User([User]) --> Web[Blazor Server\nFrontend]
    Web --> API[.NET 8 Web API\nOrchestration]
    API --> AI[Python FastAPI\nWhisperX + pyannote]
    API --> FFmpeg[FFmpeg\nAudio Extraction]
    AI --> WhisperX[WhisperX\nTranscription]
    AI --> Pyannote[pyannote.audio\nSpeaker Diarization]
```

Three services communicate over HTTP. The .NET API orchestrates file validation, audio extraction, and AI service calls. The Python service handles the computationally intensive ML workloads. See [ARCHITECTURE.md](ARCHITECTURE.md) for detailed design decisions.

## Features

- Upload audio (MP3, WAV, M4A, OGG, FLAC) or video (MP4, MKV, MOV, AVI, WEBM)
- Automatic audio extraction from video via FFmpeg
- AI transcription with WhisperX (word-level timestamps)
- Speaker diarization with pyannote.audio
- Structured draft output with speaker labels, timestamps, and section breaks
- Speaker summary with segment counts
- Export to Markdown and JSON
- Demo mode with realistic sample output
- Separate fallback behavior for development convenience
- Docker Compose for local development
- Lean Azure deployment (free tier, $0/month)

## Quick Start

```bash
docker-compose up --build
```

Then open [http://localhost:5001](http://localhost:5001).

| Service | URL |
|---------|-----|
| Frontend | http://localhost:5001 |
| API | http://localhost:5000 |
| API Swagger | http://localhost:5000/swagger |
| AI Service | http://localhost:8000 |
| Health checks | `/health` on each service |

## Sample Output

```
============================================================
DRAFT MEETING TRANSCRIPT
============================================================
Status: AI-Generated Draft -- Requires Human Review

Meeting Details
---------------
Title: Education Committee Meeting -- Lakewood District School Board
Date: March 15, 2026
Duration: 1 hour 23 minutes
Speakers Identified: 6

Speaker Summary
---------------
Speaker 1: 9 segments (most active)
Speaker 2: 5 segments
Speaker 4: 5 segments
Speaker 3: 5 segments
Speaker 5: 2 segments
Speaker 6: 2 segments

Transcript
----------

--- Section 1 (detected from pause at 00:00:15) ---

[00:00:15] Speaker 1
Good evening, everyone. I would like to call this meeting of the
Lakewood District School Board Education Committee to order...

[00:00:30] Speaker 6
Thank you, Chair Thompson. For the record, I note that all six
committee members are present, along with senior staff.
```

See [samples/sample-output/](samples/sample-output/) for full Markdown and JSON exports.

## Technology Stack

| Component | Technology |
|-----------|-----------|
| Frontend | Blazor Server (.NET 8) |
| API | ASP.NET Core 8 Web API |
| AI Service | Python 3.11, FastAPI |
| Transcription | WhisperX |
| Speaker Diarization | pyannote.audio |
| Audio Processing | FFmpeg |
| Containerization | Docker, Docker Compose |
| Cloud | Azure App Service (F1 free tier) |
| CI | GitHub Actions |

## Project Structure

```
TranscriptReview/
  src/
    TranscriptReview.Api/       .NET 8 Web API (orchestration, export)
    TranscriptReview.Web/       Blazor Server frontend
    ai-service/                 Python FastAPI (WhisperX, pyannote)
  tests/
    TranscriptReview.Api.Tests/ xUnit tests
  docs/                         Architecture, API reference, guides
  samples/sample-output/        Example Markdown and JSON exports
  scripts/                      Azure deployment scripts
  .github/workflows/            CI pipeline
  docker-compose.yml            Local development orchestration
```

## Configuration

| Variable | Default | Description |
|----------|---------|-------------|
| `AiService__BaseUrl` | `http://localhost:8000` | Python AI service URL |
| `AiService__DemoMode` | `false` | Return pre-computed sample output |
| `AiService__AllowFallbackOnFailure` | `true` (dev) | Graceful fallback if AI unreachable |
| `AiService__TimeoutSeconds` | `600` | AI service request timeout |
| `ApiBaseUrl` | `http://localhost:5000` | API URL for the frontend |
| `WHISPER_MODEL_SIZE` | `base` | Whisper model (tiny/base/small/medium/large) |
| `WHISPER_DEVICE` | `cpu` | Processing device (`cpu` or `cuda`) |
| `HF_TOKEN` | _(empty)_ | HuggingFace token for pyannote models |
| `MediaProcessing__MaxFileSizeMb` | `2048` | Maximum upload file size |

## Azure Deployment

Deploy a demo instance to Azure App Service (free tier):

```powershell
.\scripts\deploy-azure.ps1 -AppName "your-unique-name"
```

See [Azure Demo Deployment Guide](docs/azure-demo-deployment-guide.md) for full instructions, manual steps, and optional live AI with Azure Container Instances.

## Known Limitations

- Speaker diarization accuracy varies with audio quality, microphone distance, and number of speakers
- Mixed-language audio may reduce accuracy
- CPU processing is slow (~10x real-time); GPU recommended for recordings over 15 minutes
- Speaker labels are algorithmic (Speaker 1, Speaker 2) and must be manually mapped to names
- Output is a draft requiring human validation
- Section detection is heuristic (silence gaps) and may not align with agenda items

## Privacy and Data Handling

- Uploaded files are processed in-memory and temporary storage only
- Temp files are automatically cleaned up after processing
- No persistent database in MVP
- No real meeting recordings included in repository
- All output includes an AI-generated draft disclaimer
- See [ARCHITECTURE.md](ARCHITECTURE.md) for production security considerations

## Documentation

- [Architecture and ADRs](ARCHITECTURE.md)
- [Setup Guide](docs/setup-guide.md)
- [API Reference](docs/api-reference.md)
- [Azure Deployment Guide](docs/azure-demo-deployment-guide.md)
- [Sample Output](docs/sample-output.md)

## License

MIT License
