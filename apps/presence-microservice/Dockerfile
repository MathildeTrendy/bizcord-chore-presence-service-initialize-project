# ---------- Runtime base (lille, kun til at køre appen)
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
# Vi lytter på 8080 i containeren
EXPOSE 8080
# Kør Kestrel på 0.0.0.0:8080
ENV ASPNETCORE_URLS=http://+:8080

# ---------- Build stage (har SDK, bruges til restore/build/publish)
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Kopiér KUN .csproj først for at udnytte Docker cache ved restore
COPY src/Presence.Api/Presence.Api.csproj src/Presence.Api/
COPY src/PresenceMicroservice.Shared/PresenceMicroservice.Shared.csproj src/PresenceMicroservice.Shared/

# Restore (på baggrund af csproj-filerne)
RUN dotnet restore src/Presence.Api/Presence.Api.csproj

# Kopiér resten af koden
COPY . .

# Byg og publicér (Release) til en mappe, der kan kopieres over i final image
RUN dotnet publish src/Presence.Api/Presence.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

# ---------- Final image (kun runtime + publiceret output)
FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Presence.Api.dll"]
