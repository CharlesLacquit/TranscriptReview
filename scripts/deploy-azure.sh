#!/usr/bin/env bash
set -euo pipefail

#
# Deploy TranscriptReview to Azure App Service (free tier, demo mode).
#
# Usage:
#   ./scripts/deploy-azure.sh [resource-group] [app-name] [location]
#
# Defaults:
#   resource-group: rg-transcript-review
#   app-name:       transcript-review-demo
#   location:       canadacentral
#
# Prerequisites: Azure CLI (az) logged in, .NET 8 SDK.
#

RESOURCE_GROUP="${1:-rg-transcript-review}"
APP_NAME="${2:-transcript-review-demo}"
LOCATION="${3:-canadacentral}"

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
PROJECT_ROOT="$SCRIPT_DIR/.."

echo "=== TranscriptReview Azure Demo Deployment ==="
echo ""

# Check prerequisites
echo "Checking prerequisites..."
az --version | head -1
dotnet --version

# Create resource group
echo ""
echo "Creating resource group: $RESOURCE_GROUP..."
az group create --name "$RESOURCE_GROUP" --location "$LOCATION" --output table

# Create App Service Plan (F1 Free)
PLAN_NAME="${APP_NAME}-plan"
echo ""
echo "Creating App Service Plan: $PLAN_NAME (F1 Free)..."
az appservice plan create \
    --name "$PLAN_NAME" \
    --resource-group "$RESOURCE_GROUP" \
    --sku F1 \
    --is-linux \
    --output table

# Create Web App
echo ""
echo "Creating Web App: $APP_NAME..."
az webapp create \
    --name "$APP_NAME" \
    --resource-group "$RESOURCE_GROUP" \
    --plan "$PLAN_NAME" \
    --runtime "DOTNETCORE:8.0" \
    --output table

# Configure app settings
echo ""
echo "Configuring app settings (demo mode)..."
az webapp config appsettings set \
    --name "$APP_NAME" \
    --resource-group "$RESOURCE_GROUP" \
    --settings \
        ASPNETCORE_ENVIRONMENT=Azure \
        HostApi=true \
        ApiBaseUrl=http://localhost:8080 \
        AiService__DemoMode=true \
        AiService__AllowFallbackOnFailure=false \
        AiService__BaseUrl=http://localhost:8000 \
        MediaProcessing__MaxFileSizeMb=500 \
        MediaProcessing__FfmpegPath=ffmpeg \
    --output table

# Publish
echo ""
echo "Publishing application..."
PUBLISH_DIR="$PROJECT_ROOT/publish"
rm -rf "$PUBLISH_DIR"
dotnet publish "$PROJECT_ROOT/src/TranscriptReview.Web/TranscriptReview.Web.csproj" \
    -c Release \
    -o "$PUBLISH_DIR"

# Zip deploy
echo ""
echo "Creating deployment package..."
ZIP_PATH="$PROJECT_ROOT/publish.zip"
rm -f "$ZIP_PATH"
cd "$PUBLISH_DIR" && zip -r "$ZIP_PATH" . && cd "$PROJECT_ROOT"

echo ""
echo "Deploying to Azure..."
az webapp deployment source config-zip \
    --name "$APP_NAME" \
    --resource-group "$RESOURCE_GROUP" \
    --src "$ZIP_PATH" \
    --output table

URL="https://$APP_NAME.azurewebsites.net"
echo ""
echo "=== Deployment Complete ==="
echo "Live URL: $URL"
echo "Health:   $URL/health"
echo ""
echo "To tear down:"
echo "  az group delete --name $RESOURCE_GROUP --yes --no-wait"

# Cleanup
rm -f "$ZIP_PATH"
rm -rf "$PUBLISH_DIR"
