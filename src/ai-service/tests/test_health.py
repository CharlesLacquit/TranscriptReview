import pytest
from fastapi.testclient import TestClient

from main import app

client = TestClient(app)


def test_health_returns_200():
    response = client.get("/health")
    assert response.status_code == 200


def test_health_status_is_healthy():
    response = client.get("/health")
    data = response.json()
    assert data["status"] == "healthy"


def test_health_service_name():
    response = client.get("/health")
    data = response.json()
    assert data["service"] == "ai-service"


def test_health_includes_timestamp():
    response = client.get("/health")
    data = response.json()
    assert "timestamp" in data
    assert data["timestamp"] is not None


def test_health_includes_models():
    response = client.get("/health")
    data = response.json()
    assert "models" in data
    assert data["models"]["whisper"] == "not_loaded"
    assert data["models"]["diarization"] == "not_loaded"
