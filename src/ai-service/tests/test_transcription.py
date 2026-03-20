"""
Unit tests for TranscriptionService.

whisperx is NOT installed in the test environment. Tests use a
FakeTranscriptionService subclass that overrides the internal helpers
(_load_model, _load_audio, _run_transcription) so no real model is loaded.
"""
import os
import tempfile
from typing import Any

import pytest

from services.transcription import TranscriptionService


# ---------------------------------------------------------------------------
# Fake helpers
# ---------------------------------------------------------------------------

FAKE_RAW_RESULT = {
    "language": "en",
    "segments": [
        {"start": 0.0, "end": 2.5, "text": "Hello world"},
        {"start": 2.5, "end": 5.0, "text": "This is a test"},
        {"start": 5.0, "end": 8.0, "text": "Goodbye"},
    ],
}

FAKE_RAW_RESULT_WITH_EMPTY = {
    "language": "fr",
    "segments": [
        {"start": 0.0, "end": 2.0, "text": "Bonjour"},
        {"start": 2.0, "end": 3.0, "text": "   "},   # whitespace-only — should be filtered
        {"start": 3.0, "end": 4.0, "text": ""},       # empty — should be filtered
        {"start": 4.0, "end": 6.0, "text": "Au revoir"},
    ],
}


class _FakeModel:
    """Minimal stand-in for a whisperx model."""

    def __init__(self, result: dict) -> None:
        self._result = result

    def transcribe(self, audio: Any, batch_size: int = 16) -> dict:
        return self._result


class FakeTranscriptionService(TranscriptionService):
    """
    Subclass that avoids touching the filesystem or importing whisperx.
    Callers may set `fake_result` before calling transcribe().
    """

    def __init__(self, fake_result: dict | None = None) -> None:
        super().__init__(model_size="base", device="cpu", compute_type="int8")
        self._fake_result = fake_result if fake_result is not None else FAKE_RAW_RESULT

    def _load_model(self) -> Any:
        if self._model is None:
            self._model = _FakeModel(self._fake_result)
        return self._model

    def _load_audio(self, audio_path: str) -> Any:
        return b"fake_audio_bytes"

    def _run_transcription(self, model: Any, audio: Any) -> dict:
        return model.transcribe(audio)


class ErrorTranscriptionService(FakeTranscriptionService):
    """Service whose _run_transcription raises to simulate whisperx errors."""

    def _run_transcription(self, model: Any, audio: Any) -> dict:
        raise Exception("whisperx internal error")


# ---------------------------------------------------------------------------
# Helpers
# ---------------------------------------------------------------------------

def _make_tmp_audio_file() -> str:
    """Create a real (empty) temp file on disk and return its path."""
    fd, path = tempfile.mkstemp(suffix=".wav")
    os.close(fd)
    return path


# ---------------------------------------------------------------------------
# Tests
# ---------------------------------------------------------------------------

def test_transcribe_returns_segments():
    svc = FakeTranscriptionService()
    path = _make_tmp_audio_file()
    try:
        result = svc.transcribe(path)
    finally:
        os.unlink(path)

    assert len(result.segments) == 3


def test_transcribe_segments_have_unknown_speaker():
    svc = FakeTranscriptionService()
    path = _make_tmp_audio_file()
    try:
        result = svc.transcribe(path)
    finally:
        os.unlink(path)

    for seg in result.segments:
        assert seg.speaker == "UNKNOWN"


def test_transcribe_sets_language():
    svc = FakeTranscriptionService()
    path = _make_tmp_audio_file()
    try:
        result = svc.transcribe(path)
    finally:
        os.unlink(path)

    assert result.language == "en"


def test_transcribe_duration_matches_last_segment_end():
    svc = FakeTranscriptionService()
    path = _make_tmp_audio_file()
    try:
        result = svc.transcribe(path)
    finally:
        os.unlink(path)

    assert result.duration == pytest.approx(8.0)


def test_transcribe_file_not_found_raises_value_error():
    svc = FakeTranscriptionService()
    with pytest.raises(ValueError, match="Audio file not found"):
        svc.transcribe("/nonexistent/path/that/does/not/exist.wav")


def test_transcribe_whisperx_error_raises_runtime_error():
    svc = ErrorTranscriptionService()
    path = _make_tmp_audio_file()
    try:
        with pytest.raises(RuntimeError, match="Transcription failed"):
            svc.transcribe(path)
    finally:
        os.unlink(path)


def test_empty_segments_are_filtered():
    svc = FakeTranscriptionService(fake_result=FAKE_RAW_RESULT_WITH_EMPTY)
    path = _make_tmp_audio_file()
    try:
        result = svc.transcribe(path)
    finally:
        os.unlink(path)

    # Only "Bonjour" and "Au revoir" should survive; whitespace and empty filtered
    assert len(result.segments) == 2
    assert result.segments[0].text == "Bonjour"
    assert result.segments[1].text == "Au revoir"


def test_is_loaded_false_before_transcription():
    svc = FakeTranscriptionService()
    assert svc.is_loaded is False


def test_is_loaded_true_after_transcription():
    svc = FakeTranscriptionService()
    path = _make_tmp_audio_file()
    try:
        svc.transcribe(path)
    finally:
        os.unlink(path)

    assert svc.is_loaded is True
