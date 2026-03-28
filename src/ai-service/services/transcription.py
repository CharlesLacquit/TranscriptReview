import logging
import os
import time
from typing import Any

from models.transcript import TranscriptResult, TranscriptSegment

logger = logging.getLogger(__name__)


class TranscriptionService:
    """
    Wraps WhisperX to produce transcript segments with timestamps.
    Speaker labels default to "UNKNOWN" and are replaced by the
    diarization merge step when speaker diarization is enabled.
    """

    def __init__(self, model_size: str, device: str, compute_type: str) -> None:
        self.model_size = model_size
        self.device = device
        self.compute_type = compute_type
        self._model: Any = None

    # --- Public API ---

    def transcribe(self, audio_path: str) -> TranscriptResult:
        """
        Transcribe the audio file at audio_path.
        Returns a TranscriptResult with segments. Speaker is "UNKNOWN" for all segments.
        Raises ValueError if the file does not exist.
        Raises RuntimeError if transcription fails.
        """
        if not os.path.exists(audio_path):
            raise ValueError(f"Audio file not found: {audio_path}")

        start_time = time.monotonic()
        try:
            model = self._load_model()
            audio = self._load_audio(audio_path)
            result = self._run_transcription(model, audio)
        except (ValueError, RuntimeError):
            raise
        except IndexError:
            # whisperx raises IndexError when VAD finds no speech segments
            logger.warning("No speech detected in audio file: %s", audio_path)
            return TranscriptResult(
                segments=[],
                duration=0.0,
                speaker_count=0,
                mode="live",
                language="unknown",
            )
        except Exception as exc:
            raise RuntimeError(f"Transcription failed: {exc}") from exc

        raw_segments: list[dict] = result.get("segments", [])
        language: str = result.get("language", "unknown")

        segments = self._build_segments(raw_segments)

        duration = segments[-1].end if segments else 0.0

        elapsed = time.monotonic() - start_time
        logger.info(
            "Transcription complete: segments=%d language=%s duration=%.2fs elapsed=%.2fs",
            len(segments),
            language,
            duration,
            elapsed,
        )

        return TranscriptResult(
            segments=segments,
            duration=duration,
            speaker_count=0,
            mode="live",
            language=language,
        )

    @property
    def is_loaded(self) -> bool:
        """True if the Whisper model is loaded in memory."""
        return self._model is not None

    # --- Internal helpers (overridable in tests) ---

    def _load_model(self) -> Any:
        """Lazy-loads and returns the WhisperX model. Caches in self._model."""
        if self._model is None:
            logger.info(
                "Loading WhisperX model: size=%s device=%s compute_type=%s",
                self.model_size,
                self.device,
                self.compute_type,
            )
            import whisperx  # imported lazily so tests can mock it

            self._model = whisperx.load_model(
                self.model_size,
                self.device,
                compute_type=self.compute_type,
            )
            logger.info("WhisperX model loaded.")
        return self._model

    def _load_audio(self, audio_path: str) -> Any:
        """Load audio array via whisperx. Overridable in tests."""
        import whisperx

        return whisperx.load_audio(audio_path)

    def _run_transcription(self, model: Any, audio: Any) -> dict:
        """Run model.transcribe(). Overridable in tests."""
        return model.transcribe(audio, batch_size=16)

    def _build_segments(self, raw_segments: list[dict]) -> list[TranscriptSegment]:
        """Convert raw whisperx segment dicts to TranscriptSegment list."""
        segments = []
        for seg in raw_segments:
            text = seg.get("text", "").strip()
            if not text:
                continue
            segments.append(
                TranscriptSegment(
                    start=float(seg.get("start", 0.0)),
                    end=float(seg.get("end", 0.0)),
                    text=text,
                    speaker="UNKNOWN",  # replaced by diarization merge when enabled
                )
            )
        return segments
