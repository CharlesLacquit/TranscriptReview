import numpy as np  # noqa: E402 — must patch before pyannote imports
if not hasattr(np, "NaN"):
    np.NaN = np.nan

# Patch torch.load: PyTorch 2.6 defaults weights_only=True which breaks pyannote 3.1.1
# model loading (omegaconf types aren't in the safe globals list).
import torch
_orig_torch_load = torch.load
def _patched_torch_load(*args, **kwargs):
    kwargs["weights_only"] = False
    return _orig_torch_load(*args, **kwargs)
torch.load = _patched_torch_load

# Patch pyannote Inference to accept 'token' kwarg (whisperx passes it, pyannote 3.1.1 doesn't accept it)
import pyannote.audio.core.inference as _inf
_OrigInference = _inf.Inference.__init__
def _patched_init(self, *args, **kwargs):
    kwargs.pop("token", None)
    return _OrigInference(self, *args, **kwargs)
_inf.Inference.__init__ = _patched_init

import logging
import os
import tempfile
from datetime import datetime, timezone

from fastapi import Depends, FastAPI, File, HTTPException, UploadFile
from fastapi.middleware.cors import CORSMiddleware

from config import Settings, get_settings
from models.transcript import TranscriptResult
from services.diarization import DiarizationService
from services.merge import merge_transcript_with_speakers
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

# Module-level singleton for the diarization service
_diarization_service: DiarizationService | None = None


def get_transcription_service(settings: Settings) -> TranscriptionService:
    global _transcription_service
    if _transcription_service is None:
        _transcription_service = TranscriptionService(
            model_size=settings.whisper_model_size,
            device=settings.whisper_device,
            compute_type=settings.whisper_compute_type,
        )
    return _transcription_service


def get_diarization_service(settings: Settings) -> DiarizationService:
    global _diarization_service
    if _diarization_service is None:
        _diarization_service = DiarizationService(
            hf_token=settings.hf_token,
            device=settings.whisper_device,
        )
    return _diarization_service


@app.get("/health")
async def health(settings: Settings = Depends(get_settings)):
    """Returns service health status and model load state."""
    svc = get_transcription_service(settings)  # don't trigger load, just check
    diarization_svc = _diarization_service
    return {
        "status": "healthy",
        "service": "ai-service",
        "timestamp": datetime.now(timezone.utc).isoformat(),
        "models": {
            "whisper": "loaded" if svc.is_loaded else "not_loaded",
            "diarization": "loaded" if diarization_svc and diarization_svc.is_loaded else "not_loaded",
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
    If HF_TOKEN is configured, speaker diarization is applied automatically.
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

        # Step 1: Transcribe
        svc = get_transcription_service(settings)
        result = svc.transcribe(tmp_path)

        # Step 2: Diarize (if HF_TOKEN is configured)
        if settings.hf_token:
            d_svc = get_diarization_service(settings)
            diarization = d_svc.diarize(tmp_path)
            # Step 3: Merge
            result = TranscriptResult(
                segments=merge_transcript_with_speakers(result.segments, diarization.turns),
                duration=result.duration,
                speaker_count=diarization.speaker_count,
                mode="live",
                language=result.language,
            )
        else:
            logger.warning("HF_TOKEN not set — skipping speaker diarization")

    except ValueError as exc:
        raise HTTPException(status_code=400, detail=str(exc))
    except RuntimeError as exc:
        raise HTTPException(status_code=500, detail=str(exc))
    finally:
        if tmp_path and os.path.exists(tmp_path):
            os.unlink(tmp_path)

    return result
