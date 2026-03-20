import os
import tempfile

import pytest

from models.transcript import DiarizationResult, SpeakerTurn
from services.diarization import DiarizationService


# --- Fakes for pyannote objects ---


class FakeSegment:
    def __init__(self, start: float, end: float):
        self.start = start
        self.end = end


class FakeAnnotation:
    def __init__(self, tracks: list[tuple[FakeSegment, str, str]]):
        self._tracks = tracks

    def itertracks(self, yield_label: bool = False):
        return iter(self._tracks)


class FakeDiarizationService(DiarizationService):
    """Subclass that bypasses real pyannote loading."""

    def __init__(self, annotation: FakeAnnotation, hf_token: str = "fake-token", device: str = "cpu"):
        super().__init__(hf_token=hf_token, device=device)
        self._fake_annotation = annotation

    def _load_pipeline(self):
        # Return a sentinel; we override _run_pipeline too
        self._pipeline = "fake-pipeline"
        return self._pipeline

    def _run_pipeline(self, pipeline, audio_path: str):
        return self._fake_annotation


def _make_tmp_file() -> str:
    """Create a temporary file that exists on disk."""
    fd, path = tempfile.mkstemp(suffix=".wav")
    os.close(fd)
    return path


class TestDiarization:
    def test_diarize_returns_speaker_turns(self):
        annotation = FakeAnnotation([
            (FakeSegment(0.0, 5.0), "A", "SPEAKER_00"),
            (FakeSegment(5.0, 10.0), "A", "SPEAKER_01"),
            (FakeSegment(10.0, 15.0), "A", "SPEAKER_02"),
        ])
        svc = FakeDiarizationService(annotation)
        tmp = _make_tmp_file()
        try:
            result = svc.diarize(tmp)
            assert len(result.turns) == 3
        finally:
            os.unlink(tmp)

    def test_diarize_normalizes_speaker_labels(self):
        annotation = FakeAnnotation([
            (FakeSegment(0.0, 5.0), "A", "SPEAKER_00"),
            (FakeSegment(5.0, 10.0), "A", "SPEAKER_01"),
        ])
        svc = FakeDiarizationService(annotation)
        tmp = _make_tmp_file()
        try:
            result = svc.diarize(tmp)
            assert result.turns[0].speaker == "Speaker 1"
            assert result.turns[1].speaker == "Speaker 2"
        finally:
            os.unlink(tmp)

    def test_diarize_preserves_first_appearance_order(self):
        # SPEAKER_02 speaks first, so it becomes "Speaker 1"
        annotation = FakeAnnotation([
            (FakeSegment(0.0, 5.0), "A", "SPEAKER_02"),
            (FakeSegment(5.0, 10.0), "A", "SPEAKER_00"),
            (FakeSegment(10.0, 15.0), "A", "SPEAKER_01"),
        ])
        svc = FakeDiarizationService(annotation)
        tmp = _make_tmp_file()
        try:
            result = svc.diarize(tmp)
            assert result.turns[0].speaker == "Speaker 1"
            assert result.turns[1].speaker == "Speaker 2"
            assert result.turns[2].speaker == "Speaker 3"
        finally:
            os.unlink(tmp)

    def test_diarize_speaker_count(self):
        annotation = FakeAnnotation([
            (FakeSegment(0.0, 5.0), "A", "SPEAKER_00"),
            (FakeSegment(5.0, 10.0), "A", "SPEAKER_01"),
            (FakeSegment(10.0, 15.0), "A", "SPEAKER_00"),  # same speaker again
        ])
        svc = FakeDiarizationService(annotation)
        tmp = _make_tmp_file()
        try:
            result = svc.diarize(tmp)
            assert result.speaker_count == 2
        finally:
            os.unlink(tmp)

    def test_diarize_file_not_found_raises_value_error(self):
        annotation = FakeAnnotation([])
        svc = FakeDiarizationService(annotation)
        with pytest.raises(ValueError, match="Audio file not found"):
            svc.diarize("/nonexistent/path/audio.wav")

    def test_diarize_no_hf_token_raises_value_error(self):
        annotation = FakeAnnotation([])
        svc = FakeDiarizationService(annotation, hf_token="")
        tmp = _make_tmp_file()
        try:
            with pytest.raises(ValueError, match="HuggingFace token"):
                svc.diarize(tmp)
        finally:
            os.unlink(tmp)

    def test_is_loaded_false_initially(self):
        svc = DiarizationService(hf_token="fake-token")
        assert svc.is_loaded is False
