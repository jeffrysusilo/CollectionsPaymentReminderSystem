# Build Stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution and project files
COPY ["CollectionsPaymentReminderSystem.sln", "./"]
COPY ["src/CollectionsPaymentReminderSystem.API/CollectionsPaymentReminderSystem.API.csproj", "src/CollectionsPaymentReminderSystem.API/"]
COPY ["src/CollectionsPaymentReminderSystem.Application/CollectionsPaymentReminderSystem.Application.csproj", "src/CollectionsPaymentReminderSystem.Application/"]
COPY ["src/CollectionsPaymentReminderSystem.Domain/CollectionsPaymentReminderSystem.Domain.csproj", "src/CollectionsPaymentReminderSystem.Domain/"]
COPY ["src/CollectionsPaymentReminderSystem.Infrastructure/CollectionsPaymentReminderSystem.Infrastructure.csproj", "src/CollectionsPaymentReminderSystem.Infrastructure/"]

# Restore dependencies
RUN dotnet restore

# Copy entire source code
COPY . .

# Build and publish
WORKDIR "/src/src/CollectionsPaymentReminderSystem.API"
RUN dotnet build "CollectionsPaymentReminderSystem.API.csproj" -c Release -o /app/build
RUN dotnet publish "CollectionsPaymentReminderSystem.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime Stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Install curl for healthcheck
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

# Copy published files
COPY --from=build /app/publish .

# Create non-root user
RUN useradd -m -u 1000 appuser && chown -R appuser:appuser /app
USER appuser

# Expose ports
EXPOSE 8080
EXPOSE 8081

# Set environment
ENV ASPNETCORE_URLS=http://+:8080
ENV DOTNET_RUNNING_IN_CONTAINER=true

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=40s --retries=3 \
  CMD curl --fail http://localhost:8080/health || exit 1

# Start application
ENTRYPOINT ["dotnet", "CollectionsPaymentReminderSystem.API.dll"]
