# Transcript Review

> AI-assisted draft transcript and meeting minutes generator for formal proceedings.

**Status:** Work in progress — Phase 1 scaffolding complete.

Full documentation coming in Phase 8.

## Quick Start

```bash
docker-compose up --build
```

Services:
- Blazor Frontend: http://localhost:5001
- .NET API: http://localhost:5000
- Python AI Service: http://localhost:8000
- API Health: http://localhost:5000/health
- AI Service Health: http://localhost:8000/health

## Live Demo

> **[https://transcript-review-demo.azurewebsites.net](https://transcript-review-demo.azurewebsites.net)**
>
> The demo runs in demo mode with pre-computed sample output.
> Run locally with Docker Compose for live AI processing.

## Azure Deployment

Deploy your own demo instance to Azure App Service (free tier):

```powershell
.\scripts\deploy-azure.ps1 -AppName "your-unique-name"
```

```bash
./scripts/deploy-azure.sh rg-transcript-review your-unique-name canadacentral
```

See [Azure Demo Deployment Guide](docs/azure-demo-deployment-guide.md) for full instructions.
