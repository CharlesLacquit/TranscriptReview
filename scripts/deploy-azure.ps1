#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Deploy TranscriptReview to Azure App Service (free tier, demo mode).
.DESCRIPTION
    Creates an Azure resource group, App Service Plan (F1 free tier, Linux),
    and Web App. Publishes the combined Web + API application and configures
    demo mode. Requires Azure CLI (az) to be installed and logged in.
.PARAMETER ResourceGroup
    Azure resource group name. Default: rg-transcript-review
.PARAMETER AppName
    Azure Web App name (must be globally unique). Default: transcript-review-demo
.PARAMETER Location
    Azure region. Default: canadacentral
#>

param(
    [string]$ResourceGroup = "rg-transcript-review",
    [string]$AppName = "transcript-review-demo",
    [string]$Location = "canadacentral"
)

$ErrorActionPreference = "Stop"

Write-Host "=== TranscriptReview Azure Demo Deployment ===" -ForegroundColor Cyan
Write-Host ""

# Step 1: Check prerequisites
Write-Host "Checking prerequisites..." -ForegroundColor Yellow
try { az --version | Select-Object -First 1 } catch { Write-Error "Azure CLI (az) is required. Install from https://aka.ms/install-azure-cli"; exit 1 }
try { dotnet --version } catch { Write-Error ".NET 8 SDK is required. Install from https://dot.net/download"; exit 1 }

# Step 2: Create resource group
Write-Host "`nCreating resource group: $ResourceGroup..." -ForegroundColor Yellow
az group create --name $ResourceGroup --location $Location --output table

# Step 3: Create App Service Plan (F1 free tier, Linux)
$planName = "$AppName-plan"
Write-Host "`nCreating App Service Plan: $planName (F1 Free)..." -ForegroundColor Yellow
az appservice plan create `
    --name $planName `
    --resource-group $ResourceGroup `
    --sku F1 `
    --is-linux `
    --output table

# Step 4: Create Web App
Write-Host "`nCreating Web App: $AppName..." -ForegroundColor Yellow
az webapp create `
    --name $AppName `
    --resource-group $ResourceGroup `
    --plan $planName `
    --runtime "DOTNETCORE:8.0" `
    --output table

# Step 5: Configure app settings
Write-Host "`nConfiguring app settings (demo mode)..." -ForegroundColor Yellow
az webapp config appsettings set `
    --name $AppName `
    --resource-group $ResourceGroup `
    --settings `
        ASPNETCORE_ENVIRONMENT=Azure `
        HostApi=true `
        ApiBaseUrl=http://localhost:8080 `
        AiService__DemoMode=true `
        AiService__AllowFallbackOnFailure=false `
        AiService__BaseUrl=http://localhost:8000 `
        MediaProcessing__MaxFileSizeMb=500 `
        MediaProcessing__FfmpegPath=ffmpeg `
    --output table

# Step 6: Publish the application
Write-Host "`nPublishing application..." -ForegroundColor Yellow
$publishDir = Join-Path $PSScriptRoot ".." "publish"
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }

dotnet publish (Join-Path $PSScriptRoot ".." "src" "TranscriptReview.Web" "TranscriptReview.Web.csproj") `
    -c Release `
    -o $publishDir

# Step 7: Create zip for deployment
Write-Host "`nCreating deployment package..." -ForegroundColor Yellow
$zipPath = Join-Path $PSScriptRoot ".." "publish.zip"
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }

Compress-Archive -Path "$publishDir/*" -DestinationPath $zipPath -Force

# Step 8: Deploy via zip
Write-Host "`nDeploying to Azure..." -ForegroundColor Yellow
az webapp deployment source config-zip `
    --name $AppName `
    --resource-group $ResourceGroup `
    --src $zipPath `
    --output table

# Step 9: Show results
$url = "https://$AppName.azurewebsites.net"
Write-Host "`n=== Deployment Complete ===" -ForegroundColor Green
Write-Host "Live URL: $url" -ForegroundColor Cyan
Write-Host "Health:   $url/health" -ForegroundColor Cyan
Write-Host ""
Write-Host "To tear down:" -ForegroundColor Yellow
Write-Host "  az group delete --name $ResourceGroup --yes --no-wait"
Write-Host ""

# Cleanup
Remove-Item $zipPath -Force -ErrorAction SilentlyContinue
Remove-Item $publishDir -Recurse -Force -ErrorAction SilentlyContinue
