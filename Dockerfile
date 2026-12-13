# Multi-stage .NET 8 container build (final image must stay under 150 MB)
FROM mcr.microsoft.com/dotnet/sdk:8.0-alpine AS builder
WORKDIR /src
COPY backend/CloudSpend.Api/CloudSpend.Api.csproj ./CloudSpend.Api/
RUN dotnet restore ./CloudSpend.Api/CloudSpend.Api.csproj
COPY backend/CloudSpend.Api/ ./CloudSpend.Api/
RUN dotnet publish ./CloudSpend.Api/CloudSpend.Api.csproj -c Release -o /out --no-restore -p:UseAppHost=false

# Alpine runtime: much smaller than the Debian aspnet image
FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine AS runner
WORKDIR /app
RUN apk upgrade --no-cache
COPY --from=builder /out .
# Alpine has no ICU libraries by default
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=true
# Non-root user (built into the official .NET 8 images)
USER app
# The app reads $PORT at startup (default 8080 when it is not set)
EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
  CMD wget -q -O /dev/null "http://127.0.0.1:${PORT:-8080}/health" || exit 1
ENTRYPOINT ["dotnet","CloudSpend.Api.dll"]
