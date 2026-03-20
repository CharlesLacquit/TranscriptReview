# Setup Guide

This guide covers everything needed to get TranscriptReview running locally.

## Prerequisites

Install all of the following before proceeding:

- **.NET 8 SDK** — [https://dotnet.microsoft.com/download/dotnet/8.0](https://dotnet.microsoft.com/download/dotnet/8.0)
- **Python 3.10 or 3.11** — [https://www.python.org/downloads/](https://www.python.org/downloads/)
  - Python 3.12+ is not yet validated with all AI dependencies
- **Docker Desktop** with WSL2 backend (Windows) — [https://www.docker.com/products/docker-desktop/](https://www.docker.com/products/docker-desktop/)
  - Enable WSL2 integration in Docker Desktop settings
- **FFmpeg** — [https://ffmpeg.org/download.html](https://ffmpeg.org/download.html)
  - On Windows: install via `winget install ffmpeg` or add to PATH manually
  - On Linux/macOS: `apt install ffmpeg` / `brew install ffmpeg`
- **Git** — [https://git-scm.com/](https://git-scm.com/)
- **Visual Studio Code** (recommended) with the C# Dev Kit and Python extensions

## Cloning and First-Time Setup

```bash
git clone <repo-url> TranscriptReview
cd TranscriptReview
```

Copy the environment variable template:

```bash
cp .env.example .env
```

Edit `.env` if you need to override any defaults. For local development the defaults work without changes (HuggingFace token is not required until Phase 4).

## Running with Docker Compose (Preferred)

Docker Compose is the easiest way to run all three services together:

```bash
docker-compose up --build
```

On first run this will build the Docker images, which takes a few minutes. Subsequent starts are faster:

```bash
docker-compose up
```

To stop all services:

```bash
docker-compose down
```

## Running Services Individually (Development)

Use this approach when actively developing a single service and you want faster iteration.

### .NET API

```bash
cd src/TranscriptReview.Api
dotnet run
# Listens on http://localhost:5000
```

### Blazor Frontend

```bash
cd src/TranscriptReview.Web
dotnet run
# Listens on http://localhost:5001
```

### Python AI Service

```bash
cd src/ai-service
python -m venv .venv

# Windows
.venv\Scripts\activate

# Linux / macOS
source .venv/bin/activate

pip install -r requirements.txt
uvicorn main:app --host 0.0.0.0 --port 8000 --reload
```

## Environment Variable Setup

All configurable values are documented in `.env.example`. Key variables:

| Variable | Default | Description |
|---|---|---|
| `AiService__BaseUrl` | `http://localhost:8000` | URL the .NET API uses to reach the Python service |
| `AiService__DemoMode` | `false` | Set to `true` to return stub responses without a real AI service |
| `AiService__AllowFallbackOnFailure` | `true` (Development) | Fall back gracefully if AI service is unreachable |
| `ApiBaseUrl` | `http://localhost:5000` | URL the Blazor frontend uses to reach the .NET API |
| `WHISPER_MODEL_SIZE` | `base` | Whisper model to load (tiny/base/small/medium/large) |
| `WHISPER_DEVICE` | `cpu` | `cpu` or `cuda` |
| `HF_TOKEN` | _(empty)_ | HuggingFace token — required in Phase 4 for speaker diarization |

## Health Check Verification

After starting all services, verify they are healthy:

```bash
# .NET API
curl http://localhost:5000/health

# Blazor Frontend
curl http://localhost:5001/health

# Python AI Service
curl http://localhost:8000/health
```

All three should return a JSON response with `"status": "healthy"`.

## HuggingFace Token (Phase 4)

Speaker diarization via pyannote.audio (added in Phase 4) requires accepting the model licence on HuggingFace and providing an access token.

Steps (when Phase 4 arrives):
1. Create a free account at [https://huggingface.co](https://huggingface.co)
2. Accept the licence for `pyannote/speaker-diarization-3.1`
3. Generate a read token at [https://huggingface.co/settings/tokens](https://huggingface.co/settings/tokens)
4. Set `HF_TOKEN=<your-token>` in your `.env` file

For now (Phase 1), leave `HF_TOKEN` empty.
