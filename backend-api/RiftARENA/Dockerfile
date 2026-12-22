#See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
WORKDIR /app
EXPOSE 5001

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["RiftARENA/RiftARENA.csproj", "RiftARENA/"]
RUN dotnet restore "./RiftARENA/./RiftARENA.csproj"
COPY . .
WORKDIR "/src/RiftARENA"
RUN dotnet build "./RiftARENA.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./RiftARENA.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
# Run as the image's unprivileged "app" user. It can write only the uploaded posters folder
# (a volume in docker-compose.yml); the app itself stays read-only to it.
RUN mkdir -p /app/Resources/Images && chown "$APP_UID" /app/Resources/Images
USER $APP_UID
ENTRYPOINT ["dotnet", "RiftARENA.dll"]