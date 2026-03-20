# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY TranscriptReview.Api.csproj ./
RUN dotnet restore TranscriptReview.Api.csproj

COPY . ./
RUN dotnet publish TranscriptReview.Api.csproj -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Install ffmpeg for audio/video processing
RUN apt-get update && apt-get install -y ffmpeg && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish ./

EXPOSE 5000

ENTRYPOINT ["dotnet", "TranscriptReview.Api.dll"]
