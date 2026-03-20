from pydantic_settings import BaseSettings


class Settings(BaseSettings):
    whisper_model_size: str = "base"
    whisper_device: str = "cpu"
    whisper_compute_type: str = "int8"
    hf_token: str = ""
    max_audio_duration_seconds: int = 7200
    log_level: str = "INFO"

    model_config = {"env_file": ".env", "env_file_encoding": "utf-8"}


# Module-level singleton, used via dependency injection in FastAPI
def get_settings() -> Settings:
    return Settings()
