#!/usr/bin/env pwsh
# Build all services
Write-Host "Building .NET solution..." -ForegroundColor Cyan
dotnet build TranscriptReview.sln

Write-Host "Building Docker images..." -ForegroundColor Cyan
docker-compose build
