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
