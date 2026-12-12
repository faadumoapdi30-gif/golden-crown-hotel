# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["GoldenCrownHotel/GoldenCrownHotel.csproj", "GoldenCrownHotel/"]
RUN dotnet restore "GoldenCrownHotel/GoldenCrownHotel.csproj"

COPY GoldenCrownHotel/ GoldenCrownHotel/
WORKDIR "/src/GoldenCrownHotel"
RUN dotnet publish "GoldenCrownHotel.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage (Ubuntu 24.04 base is the most reliable on Render's hosts)
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true \
    DOTNET_EnableWriteXorExecute=0 \
    DOTNET_TieredPGO=0 \
    DOTNET_gcServer=0 \
    DOTNET_GCHeapHardLimit=0x1C000000 \
    PORT=8080

COPY --from=build /app/publish .

EXPOSE 8080

# Render provides $PORT at runtime. Bind Kestrel to it (defaulting to 8080 locally).
ENTRYPOINT ["/bin/sh", "-c", "exec dotnet GoldenCrownHotel.dll --urls http://0.0.0.0:${PORT:-8080}"]
