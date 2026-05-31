# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files and restore (layer cache optimization)
COPY ["src/DoctorConnect.API/DoctorConnect.API.csproj", "DoctorConnect.API/"]
COPY ["src/DoctorConnect.Application/DoctorConnect.Application.csproj", "DoctorConnect.Application/"]
COPY ["src/DoctorConnect.Domain/DoctorConnect.Domain.csproj", "DoctorConnect.Domain/"]
COPY ["src/DoctorConnect.Infrastructure/DoctorConnect.Infrastructure.csproj", "DoctorConnect.Infrastructure/"]
RUN dotnet restore "DoctorConnect.API/DoctorConnect.API.csproj"

# Copy source and build
COPY src/ .
WORKDIR /src/DoctorConnect.API
RUN dotnet build "DoctorConnect.API.csproj" -c Release -o /app/build --no-restore

# Stage 2: Publish
FROM build AS publish
RUN dotnet publish "DoctorConnect.API.csproj" -c Release -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# Stage 3: Runtime (minimal image)
FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine AS runtime
WORKDIR /app

# Security: run as non-root
RUN addgroup -S appgroup && adduser -S appuser -G appgroup
USER appuser

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=40s --retries=3 \
    CMD wget -qO- http://localhost:8080/health || exit 1

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true

COPY --from=publish /app/publish .

EXPOSE 8080
ENTRYPOINT ["dotnet", "DoctorConnect.API.dll"]
