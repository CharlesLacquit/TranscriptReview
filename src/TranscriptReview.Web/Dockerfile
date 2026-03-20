# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY TranscriptReview.Web.csproj ./
RUN dotnet restore TranscriptReview.Web.csproj

COPY . ./
RUN dotnet publish TranscriptReview.Web.csproj -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish ./

EXPOSE 5001

ENTRYPOINT ["dotnet", "TranscriptReview.Web.dll"]
