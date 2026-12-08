# Build from the repo root:  docker build -f src/Gateway/Dockerfile .
# Stage 1: build with the full SDK.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo

# Restore first, from the project files only, so this layer is cached until a dependency changes.
COPY Directory.Build.props Directory.Packages.props ./
COPY src/ServiceDefaults/MiniTube.ServiceDefaults.csproj src/ServiceDefaults/
COPY src/Gateway/MiniTube.Gateway.csproj src/Gateway/
RUN dotnet restore src/Gateway/MiniTube.Gateway.csproj

COPY src/ServiceDefaults/ src/ServiceDefaults/
COPY src/Gateway/ src/Gateway/
RUN dotnet publish src/Gateway/MiniTube.Gateway.csproj -c Release -o /app --no-restore

# Stage 2: run on the smaller ASP.NET runtime image, as the image's non-root "app" user.
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "MiniTube.Gateway.dll"]
