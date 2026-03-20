from pydantic import BaseModel


class TranscriptSegment(BaseModel):
    """A single segment of transcribed speech."""

    start: float
    end: float
    text: str
    speaker: str


class TranscriptResult(BaseModel):
    """The full result of a transcription job."""

    segments: list[TranscriptSegment]
    duration: float
    speaker_count: int
    mode: str
    language: str = "unknown"


class TranscriptionError(BaseModel):
    """Represents an error that occurred during transcription."""

    error: str
    detail: str = ""


class HealthResponse(BaseModel):
    """Health check response model."""

    status: str
    service: str
    timestamp: str
    models: dict[str, str]
