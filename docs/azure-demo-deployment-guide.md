# Azure Demo Deployment Guide

## Overview

This guide covers deploying TranscriptReview to Azure App Service for demo purposes.
The deployment uses the **F1 free tier** and runs in **demo mode**, meaning it returns
pre-computed sample output without requiring the Python AI service.

**Estimated cost: $0/month** (free tier)

## Architecture

In Azure demo mode, the Blazor frontend and .NET API run as a **single combined application**
on one App Service instance:

```
+-------------------------------------------+
|         Azure App Service (F1)            |
|                                           |
|  +-------------+   +------------------+  |
|  | Blazor Web  |-->|  .NET API        |  |
|  | (Frontend)  |   |  (DemoMode=on)   |  |
|  +-------------+   +------------------+  |
|                                           |
|  Demo transcript from embedded resource   |
+-------------------------------------------+
```

The Python AI service is NOT deployed for the basic demo. The `HostApi` flag in
configuration tells the Web project to also register and serve the API controllers.
The `ApiClient` in the Web project calls `localhost:8080` (the same process) for
API requests.

For temporary live demos, the AI service can optionally be deployed to an Azure
Container Instance.

## Prerequisites

- Azure CLI (`az`) installed and logged in (`az login`)
- .NET 8 SDK
- An Azure subscription (free tier is sufficient)

## Quick Deploy

### Using PowerShell (Windows)

```powershell
.\scripts\deploy-azure.ps1 -AppName "your-unique-app-name"
```

### Using Bash (Linux/Mac/CI)

```bash
./scripts/deploy-azure.sh rg-transcript-review your-unique-app-name canadacentral
```

### Parameters

| Parameter | Default | Description |
|-----------|---------|-------------|
| ResourceGroup | rg-transcript-review | Azure resource group name |
| AppName | transcript-review-demo | Web App name (must be globally unique) |
| Location | canadacentral | Azure region |

## Manual Deployment

If you prefer to deploy step by step:

### 1. Create Azure Resources

```bash
az group create --name rg-transcript-review --location canadacentral

az appservice plan create \
    --name transcript-review-plan \
    --resource-group rg-transcript-review \
    --sku F1 \
    --is-linux

az webapp create \
    --name YOUR-APP-NAME \
    --resource-group rg-transcript-review \
    --plan transcript-review-plan \
    --runtime "DOTNETCORE:8.0"
```

### 2. Configure App Settings

```bash
az webapp config appsettings set \
    --name YOUR-APP-NAME \
    --resource-group rg-transcript-review \
    --settings \
        HostApi=true \
        ApiBaseUrl=http://localhost:8080 \
        AiService__DemoMode=true \
        AiService__AllowFallbackOnFailure=false
```

### 3. Publish and Deploy

```bash
dotnet publish src/TranscriptReview.Web/TranscriptReview.Web.csproj -c Release -o ./publish
cd publish && zip -r ../publish.zip .
az webapp deployment source config-zip \
    --name YOUR-APP-NAME \
    --resource-group rg-transcript-review \
    --src publish.zip
```

### 4. Verify

Visit `https://YOUR-APP-NAME.azurewebsites.net`

Check the health endpoint: `https://YOUR-APP-NAME.azurewebsites.net/health`

## How Combined Hosting Works

When `HostApi=true`, the Web project's `Program.cs` conditionally registers:

- API controllers from `TranscriptReview.Api`
- All API services (file validation, media processing, transcription orchestrator, etc.)
- The `ExceptionHandlingMiddleware` from the API project
- Polly retry policies for the AI service HTTP client

This is controlled by the `HostApi` configuration flag:
- **`false` (default)**: Web project only serves the Blazor frontend; API runs separately (docker-compose mode)
- **`true`**: Web project serves both Blazor frontend and API endpoints (Azure single-app mode)

The `ApiClient` calls `http://localhost:8080` which routes back to the same process.

## App Settings Reference

| Setting | Demo Value | Description |
|---------|------------|-------------|
| `HostApi` | `true` | Web project also serves API endpoints |
| `ApiBaseUrl` | `http://localhost:8080` | API is co-hosted on the same port |
| `AiService__DemoMode` | `true` | Return pre-computed sample output |
| `AiService__AllowFallbackOnFailure` | `false` | No ambiguity -- demo is explicit |
| `AiService__BaseUrl` | `http://localhost:8000` | Not used when DemoMode=true |
| `MediaProcessing__MaxFileSizeMb` | `500` | Reduced for free tier constraints |
| `MediaProcessing__FfmpegPath` | `ffmpeg` | System FFmpeg |

## Optional: Live Demo with Azure Container Instance

For temporary live demos where the actual AI transcription service is needed:

### 1. Deploy the AI Service

```bash
az container create \
    --resource-group rg-transcript-review \
    --name transcript-ai-service \
    --image YOUR-REGISTRY/transcript-review-ai:latest \
    --cpu 2 --memory 4 \
    --ports 8000 \
    --ip-address Public \
    --environment-variables \
        WHISPER_MODEL_SIZE=base \
        WHISPER_DEVICE=cpu \
        WHISPER_COMPUTE_TYPE=int8 \
        HF_TOKEN=your-token-here
```

### 2. Update App Settings to Use Live AI

```bash
# Get the container IP
ACI_IP=$(az container show \
    --resource-group rg-transcript-review \
    --name transcript-ai-service \
    --query ipAddress.ip -o tsv)

az webapp config appsettings set \
    --name YOUR-APP-NAME \
    --resource-group rg-transcript-review \
    --settings \
        AiService__DemoMode=false \
        AiService__BaseUrl=http://$ACI_IP:8000
```

### 3. Stop After Demo

```bash
az container stop \
    --resource-group rg-transcript-review \
    --name transcript-ai-service
```

**Estimated cost for ACI**: ~$0.05/hour (2 vCPU, 4 GB RAM). Stop when not in use.

## Optional: Authentication with Microsoft Entra

Azure App Service provides built-in authentication ("Easy Auth") with Microsoft Entra ID.
No code changes are required.

### Enable via Azure Portal

1. Go to your App Service > **Authentication**
2. Click **Add identity provider**
3. Select **Microsoft** (Entra ID)
4. Accept defaults for Express configuration
5. Save

### Enable via CLI

```bash
# Create an Entra app registration first, then:
az webapp auth microsoft update \
    --name YOUR-APP-NAME \
    --resource-group rg-transcript-review \
    --client-id YOUR-CLIENT-ID \
    --issuer https://login.microsoftonline.com/YOUR-TENANT-ID/v2.0
```

This is a platform-managed authentication layer. The application code does not need
to handle login, tokens, or sessions. All requests are authenticated before reaching
the application.

## Cost Breakdown

| Component | Tier | Monthly Cost |
|-----------|------|-------------|
| App Service Plan | F1 Free | $0 |
| Web App | (included) | $0 |
| Container Instance (optional) | Pay-per-use | ~$0.05/hr when running |
| **Total (demo only)** | | **$0** |
| **Total (with live AI)** | | **~$0.05/hr when ACI is running** |

## Tear Down

To remove all Azure resources:

```bash
az group delete --name rg-transcript-review --yes --no-wait
```

This deletes the resource group and everything in it.
