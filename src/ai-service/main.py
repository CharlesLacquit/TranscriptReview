import logging
import os
from datetime import datetime, timezone

from fastapi import FastAPI, HTTPException, UploadFile, File
from fastapi.middleware.cors import CORSMiddleware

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


@app.get("/health")
async def health():
    """Returns service health status and model load state."""
    return {
        "status": "healthy",
        "service": "ai-service",
        "timestamp": datetime.now(timezone.utc).isoformat(),
        "models": {
            "whisper": "not_loaded",
            "diarization": "not_loaded",
        },
    }


# TODO: Implement the full transcription pipeline in Phase 3.
#       Phase 3 will:
#         - Accept an audio/video file upload
#         - Extract audio via ffmpeg if necessary
#         - Run WhisperX for speech-to-text with word-level timestamps
#         - Return a TranscriptResult with segments
#       Phase 4 will add speaker diarization via pyannote.audio.
@app.post("/transcribe", status_code=501)
async def transcribe(file: UploadFile = File(...)):
    """
    Stub endpoint — transcription pipeline not yet implemented.
    Will be implemented in Phase 3.
    """
    logger.info("POST /transcribe called — returning 501 (not yet implemented)")
    raise HTTPException(
        status_code=501,
        detail="Transcription pipeline not yet implemented",
    )
