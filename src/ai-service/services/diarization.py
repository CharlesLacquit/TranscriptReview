import logging
import os
import time
from typing import Any

from models.transcript import DiarizationResult, SpeakerTurn

logger = logging.getLogger(__name__)


class DiarizationService:
    """
    Wraps pyannote.audio to identify speaker segments in audio.
    Uses the pyannote/speaker-diarization-3.1 pipeline.
    """

    def __init__(self, hf_token: str, device: str = "cpu"):
        self.hf_token = hf_token
        self.device = device
        self._pipeline: Any = None

    @property
    def is_loaded(self) -> bool:
        return self._pipeline is not None

    def diarize(self, audio_path: str) -> DiarizationResult:
        """
        Run speaker diarization on the given audio file.
        Returns DiarizationResult with speaker turns and speaker count.
        Raises ValueError if file does not exist.
        Raises RuntimeError if diarization fails.
        Raises ValueError if HF token is not configured.
        """
        # 1. Validate file exists
        if not os.path.exists(audio_path):
            raise ValueError(f"Audio file not found: {audio_path}")

        # 2. Validate HF token is set (not empty)
        if not self.hf_token:
            raise ValueError(
                "HuggingFace token (HF_TOKEN) is required for speaker diarization. "
                "Accept the model terms at https://huggingface.co/pyannote/speaker-diarization-3.1"
            )

        start_time = time.monotonic()
        try:
            # 3. Load pipeline (lazy, cached in self._pipeline)
            pipeline = self._load_pipeline()

            # 4. Run pipeline on audio file
            annotation = self._run_pipeline(pipeline, audio_path)

            # 5. Extract speaker turns from pyannote Annotation
            # 6. Normalize speaker labels to "Speaker 1", "Speaker 2", etc.
            turns = self._extract_turns(annotation)

            # 7. Return DiarizationResult
            unique_speakers = set(t.speaker for t in turns)
            speaker_count = len(unique_speakers)

            elapsed = time.monotonic() - start_time
            logger.info(
                "Diarization complete: turns=%d speakers=%d elapsed=%.2fs",
                len(turns),
                speaker_count,
                elapsed,
            )

            return DiarizationResult(turns=turns, speaker_count=speaker_count)
        except (ValueError, RuntimeError):
            raise
        except Exception as exc:
            raise RuntimeError(f"Diarization failed: {exc}") from exc

    def _load_pipeline(self) -> Any:
        """Lazy-load the pyannote pipeline. Overridable in tests."""
        if self._pipeline is None:
            if not self.hf_token:
                raise ValueError(
                    "HuggingFace token (HF_TOKEN) is required for speaker diarization. "
                    "Accept the model terms at https://huggingface.co/pyannote/speaker-diarization-3.1"
                )
            logger.info("Loading pyannote speaker diarization pipeline...")
            import torch
            from pyannote.audio import Pipeline

            try:
                self._pipeline = Pipeline.from_pretrained(
                    "pyannote/speaker-diarization-3.1",
                    use_auth_token=self.hf_token,
                )
            except TypeError:
                self._pipeline = Pipeline.from_pretrained(
                    "pyannote/speaker-diarization-3.1",
                    token=self.hf_token,
                )
            if self.device == "cpu":
                self._pipeline.to(torch.device("cpu"))
            logger.info("pyannote pipeline loaded.")
        return self._pipeline

    def _run_pipeline(self, pipeline: Any, audio_path: str) -> Any:
        """Run the diarization pipeline. Overridable in tests."""
        return pipeline(audio_path)

    def _extract_turns(self, annotation: Any) -> list[SpeakerTurn]:
        """
        Convert pyannote Annotation to list of SpeakerTurn.
        Normalizes speaker labels from pyannote's internal IDs
        (like "SPEAKER_00") to "Speaker 1", "Speaker 2", etc.
        """
        raw_turns = []
        for segment, _track, speaker_label in annotation.itertracks(yield_label=True):
            raw_turns.append((segment.start, segment.end, speaker_label))

        # Normalize speaker labels: map unique pyannote labels to "Speaker 1", "Speaker 2", ...
        # Preserve order of first appearance
        speaker_map: dict[str, str] = {}
        counter = 0
        for _, _, label in raw_turns:
            if label not in speaker_map:
                counter += 1
                speaker_map[label] = f"Speaker {counter}"

        turns = [
            SpeakerTurn(start=start, end=end, speaker=speaker_map[label])
            for start, end, label in raw_turns
        ]
        return turns
