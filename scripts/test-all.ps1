#!/usr/bin/env pwsh
# Run all tests
Write-Host "Running .NET tests..." -ForegroundColor Cyan
dotnet test TranscriptReview.sln --verbosity normal

Write-Host "Running Python tests..." -ForegroundColor Cyan
Push-Location src/ai-service
python -m pytest tests/ -v
Pop-Location
