from datetime import datetime, timezone


def get_health_status() -> dict:
    """Returns the current health status of the AI service."""
    return {
        "status": "healthy",
        "service": "ai-service",
        "timestamp": datetime.now(timezone.utc).isoformat(),
        "models": {
            "whisper": "not_loaded",
            "diarization": "not_loaded",
        },
    }
