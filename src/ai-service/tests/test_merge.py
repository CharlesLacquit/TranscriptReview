from models.transcript import SpeakerTurn, TranscriptSegment
from services.merge import merge_transcript_with_speakers


def _seg(start: float, end: float, text: str, speaker: str = "UNKNOWN") -> TranscriptSegment:
    return TranscriptSegment(start=start, end=end, text=text, speaker=speaker)


def _turn(start: float, end: float, speaker: str) -> SpeakerTurn:
    return SpeakerTurn(start=start, end=end, speaker=speaker)


class TestMerge:
    def test_merge_assigns_speaker_with_most_overlap(self):
        # Segment 0-10s, Speaker 1 covers 0-3s (3s overlap), Speaker 2 covers 3-10s (7s overlap)
        segments = [_seg(0.0, 10.0, "Hello world")]
        turns = [
            _turn(0.0, 3.0, "Speaker 1"),
            _turn(3.0, 10.0, "Speaker 2"),
        ]
        result = merge_transcript_with_speakers(segments, turns)
        assert result[0].speaker == "Speaker 2"

    def test_merge_no_turns_preserves_existing_speaker(self):
        segments = [_seg(0.0, 5.0, "Hello", speaker="UNKNOWN")]
        result = merge_transcript_with_speakers(segments, [])
        assert result[0].speaker == "UNKNOWN"

    def test_merge_no_overlap_keeps_unknown(self):
        # Segment at 50-60s, turns only cover 0-10s
        segments = [_seg(50.0, 60.0, "Late segment")]
        turns = [_turn(0.0, 10.0, "Speaker 1")]
        result = merge_transcript_with_speakers(segments, turns)
        assert result[0].speaker == "UNKNOWN"

    def test_merge_multiple_segments_different_speakers(self):
        segments = [
            _seg(0.0, 10.0, "First part"),
            _seg(10.0, 20.0, "Second part"),
            _seg(20.0, 30.0, "Third part"),
        ]
        turns = [
            _turn(0.0, 10.0, "Speaker 1"),
            _turn(10.0, 20.0, "Speaker 2"),
            _turn(20.0, 30.0, "Speaker 3"),
        ]
        result = merge_transcript_with_speakers(segments, turns)
        assert result[0].speaker == "Speaker 1"
        assert result[1].speaker == "Speaker 2"
        assert result[2].speaker == "Speaker 3"

    def test_merge_partial_overlap(self):
        # Segment 5-15s overlaps Speaker 1 (0-8s, 3s overlap) and Speaker 2 (8-20s, 7s overlap)
        segments = [_seg(5.0, 15.0, "Overlapping")]
        turns = [
            _turn(0.0, 8.0, "Speaker 1"),
            _turn(8.0, 20.0, "Speaker 2"),
        ]
        result = merge_transcript_with_speakers(segments, turns)
        assert result[0].speaker == "Speaker 2"

    def test_merge_preserves_text_and_timestamps(self):
        segments = [_seg(1.5, 4.5, "Preserved text")]
        turns = [_turn(0.0, 10.0, "Speaker 1")]
        result = merge_transcript_with_speakers(segments, turns)
        assert result[0].start == 1.5
        assert result[0].end == 4.5
        assert result[0].text == "Preserved text"

    def test_merge_all_segments_assigned(self):
        segments = [
            _seg(0.0, 5.0, "A"),
            _seg(5.0, 10.0, "B"),
            _seg(10.0, 15.0, "C"),
        ]
        turns = [
            _turn(0.0, 7.0, "Speaker 1"),
            _turn(7.0, 15.0, "Speaker 2"),
        ]
        result = merge_transcript_with_speakers(segments, turns)
        assert all(s.speaker != "UNKNOWN" for s in result)
