#!/usr/bin/env pwsh
# Run all services locally via Docker Compose
Write-Host "Starting TranscriptReview services..." -ForegroundColor Cyan
docker-compose up --build
