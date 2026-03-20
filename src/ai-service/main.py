import logging
import os
import tempfile
from datetime import datetime, timezone

from fastapi import Depends, FastAPI, File, HTTPException, UploadFile
from fastapi.middleware.cors import CORSMiddleware

from config import Settings, get_settings
from models.transcript import TranscriptResult
from services.transcription import TranscriptionService

# Configure structured logging
log_level = os.getenv("LOG_LEVEL", "INFO").upper()
logging.basicConfig(
    level=getattr(logging, log_level, logging.INFO),
    format="%(asctime)s %(levelname)s %(name)s %(message)s",
)
logger = logging.getLogger("ai-service")

app = FastAPI(
    title="TranscriptReview AI Service",
    description="Python AI service for audio transcription and speaker diarization.",
    version="0.1.0",
)

# CORS middleware
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

# Module-level singleton for the transcription service
_transcription_service: TranscriptionService | None = None


def get_transcription_service(settings: Settings) -> TranscriptionService:
    global _transcription_service
    if _transcription_service is None:
        _transcription_service = TranscriptionService(
            model_size=settings.whisper_model_size,
            device=settings.whisper_device,
            compute_type=settings.whisper_compute_type,
        )
    return _transcription_service


@app.get("/health")
async def health(settings: Settings = Depends(get_settings)):
    """Returns service health status and model load state."""
    svc = get_transcription_service(settings)  # don't trigger load, just check
    return {
        "status": "healthy",
        "service": "ai-service",
        "timestamp": datetime.now(timezone.utc).isoformat(),
        "models": {
            "whisper": "loaded" if svc.is_loaded else "not_loaded",
            "diarization": "not_loaded",  # Phase 4
        },
    }


@app.post("/transcribe", response_model=TranscriptResult)
async def transcribe(
    file: UploadFile = File(...),
    settings: Settings = Depends(get_settings),
):
    """
    Transcribe an audio file. Accepts WAV, MP3, M4A, OGG, or FLAC.
    Returns speaker-labeled transcript segments with timestamps.
    Speaker labels are 'UNKNOWN' in Phase 3; diarization is added in Phase 4.
    """
    # Determine suffix from original filename
    original_filename = file.filename or "audio"
    suffix = os.path.splitext(original_filename)[-1] or ".tmp"

    # Save upload to a temp file
    tmp_path: str = ""
    try:
        with tempfile.NamedTemporaryFile(delete=False, suffix=suffix) as tmp:
            tmp_path = tmp.name
            content = await file.read()
            tmp.write(content)

        logger.info("Received upload: filename=%s size=%d bytes", original_filename, len(content))

        svc = get_transcription_service(settings)
        result = svc.transcribe(tmp_path)
    except ValueError as exc:
        raise HTTPException(status_code=400, detail=str(exc))
    except RuntimeError as exc:
        raise HTTPException(status_code=500, detail=str(exc))
    finally:
        if tmp_path and os.path.exists(tmp_path):
            os.unlink(tmp_path)

    return result
