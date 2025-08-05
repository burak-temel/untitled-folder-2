# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution file
COPY ECommerceHub.sln ./
COPY global.json ./

# Copy project files for dependency resolution
COPY src/Shared/ECommerceHub.Shared.Common/ECommerceHub.Shared.Common.csproj src/Shared/ECommerceHub.Shared.Common/
COPY src/Shared/ECommerceHub.Shared.Domain/ECommerceHub.Shared.Domain.csproj src/Shared/ECommerceHub.Shared.Domain/
COPY src/Shared/ECommerceHub.Shared.Infrastructure/ECommerceHub.Shared.Infrastructure.csproj src/Shared/ECommerceHub.Shared.Infrastructure/
COPY src/Services/NotificationService/ECommerceHub.NotificationService.Domain/ECommerceHub.NotificationService.Domain.csproj src/Services/NotificationService/ECommerceHub.NotificationService.Domain/
COPY src/Services/NotificationService/ECommerceHub.NotificationService.Application/ECommerceHub.NotificationService.Application.csproj src/Services/NotificationService/ECommerceHub.NotificationService.Application/
COPY src/Services/NotificationService/ECommerceHub.NotificationService.Infrastructure/ECommerceHub.NotificationService.Infrastructure.csproj src/Services/NotificationService/ECommerceHub.NotificationService.Infrastructure/
COPY src/Services/NotificationService/ECommerceHub.NotificationService.API/ECommerceHub.NotificationService.API.csproj src/Services/NotificationService/ECommerceHub.NotificationService.API/

# Restore dependencies
RUN dotnet restore src/Services/NotificationService/ECommerceHub.NotificationService.API/ECommerceHub.NotificationService.API.csproj

# Copy all source code
COPY . .

# Build the application
WORKDIR /src/src/Services/NotificationService/ECommerceHub.NotificationService.API
RUN dotnet build -c Release -o /app/build

# Publish the application
RUN dotnet publish -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Install curl for health checks
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

# Copy the published application
COPY --from=build /app/publish .

# Create a non-root user
RUN adduser --disabled-password --gecos '' appuser && chown -R appuser /app
USER appuser

# Expose port
EXPOSE 8080

# Set environment variables
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "ECommerceHub.NotificationService.API.dll"]