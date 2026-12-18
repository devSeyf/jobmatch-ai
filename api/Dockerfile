# ---- Stage 1: build with the full SDK image ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the project file first and restore.
# Docker caches this layer, so packages are re-downloaded only when the .csproj changes.
COPY JobMatch.Api.csproj ./
RUN dotnet restore

# Now copy the rest of the source and publish a Release build.
COPY . ./
RUN dotnet publish -c Release -o /app/publish --no-restore

# ---- Stage 2: run with the small runtime-only image ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./

# .NET 8+ images listen on 8080 by default and run as a non-root user ("app").
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "JobMatch.Api.dll"]
