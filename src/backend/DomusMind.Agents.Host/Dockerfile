# Build context: repository root.
# docker build -f src/backend/DomusMind.Agents.Host/Dockerfile -t domusmind-agents .
# The agents host (ADR-0017) is a separate process: it pulls work from the core and keeps run records in its own database.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/backend/ src/backend/
RUN dotnet publish src/backend/DomusMind.Agents.Host/DomusMind.Agents.Host.csproj \
    -c Release \
    -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16 AS runtime
WORKDIR /app
COPY --from=build --chown=1000:1000 /app/publish .
USER 1000:1000

ARG DOMUSMIND_VERSION=local
ARG DOMUSMIND_COMMIT=unknown
ENV DOMUSMIND_VERSION=${DOMUSMIND_VERSION} \
    DOMUSMIND_COMMIT=${DOMUSMIND_COMMIT}

EXPOSE 8080
ENV ASPNETCORE_URLS=http://0.0.0.0:8080 \
    ASPNETCORE_ENVIRONMENT=Production

HEALTHCHECK --interval=30s --timeout=5s --start-period=30s --retries=3 \
    CMD ["bash", "-ec", "exec 3<>/dev/tcp/127.0.0.1/8080 && printf 'GET /alive HTTP/1.1\\r\\nHost: localhost\\r\\nConnection: close\\r\\n\\r\\n' >&3 && IFS=' ' read -r protocol status _ <&3 && [[ \"$protocol\" == HTTP/* && \"$status\" == 200 ]]"]

ENTRYPOINT ["dotnet", "DomusMind.Agents.Host.dll"]
