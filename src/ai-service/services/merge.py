import logging

from models.transcript import SpeakerTurn, TranscriptSegment

logger = logging.getLogger(__name__)


def merge_transcript_with_speakers(
    segments: list[TranscriptSegment],
    turns: list[SpeakerTurn],
) -> list[TranscriptSegment]:
    """
    Assign a speaker label to each transcript segment based on
    temporal overlap with speaker diarization turns.

    Algorithm:
    For each transcript segment, find the speaker turn with the
    greatest temporal overlap. Assign that speaker's label.
    If no overlap is found, keep the existing speaker label
    (typically "UNKNOWN").

    This is an O(n*m) approach where n = transcript segments and
    m = speaker turns. Acceptable for typical meeting lengths
    (hundreds of segments, tens of turns).
    """
    if not turns:
        logger.warning("No speaker turns provided; transcript speakers remain unchanged.")
        return segments

    merged = []
    for seg in segments:
        best_speaker = seg.speaker  # default: keep existing
        best_overlap = 0.0

        for turn in turns:
            # Calculate temporal overlap
            overlap_start = max(seg.start, turn.start)
            overlap_end = min(seg.end, turn.end)
            overlap = max(0.0, overlap_end - overlap_start)

            if overlap > best_overlap:
                best_overlap = overlap
                best_speaker = turn.speaker

        merged.append(TranscriptSegment(
            start=seg.start,
            end=seg.end,
            text=seg.text,
            speaker=best_speaker,
        ))

    assigned = sum(1 for s in merged if s.speaker != "UNKNOWN")
    logger.info(
        "Merge complete: %d/%d segments assigned a speaker.",
        assigned, len(merged),
    )
    return merged
