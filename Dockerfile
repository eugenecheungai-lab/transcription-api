# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY TranscriptionApi/TranscriptionApi.csproj TranscriptionApi/
COPY TranscriptionApi.Application/TranscriptionApi.Application.csproj TranscriptionApi.Application/
COPY TranscriptionApi.Infrastructure/TranscriptionApi.Infrastructure.csproj TranscriptionApi.Infrastructure/
RUN dotnet restore TranscriptionApi/TranscriptionApi.csproj
COPY TranscriptionApi/ TranscriptionApi/
COPY TranscriptionApi.Application/ TranscriptionApi.Application/
COPY TranscriptionApi.Infrastructure/ TranscriptionApi.Infrastructure/
WORKDIR /src/TranscriptionApi
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
USER root
RUN apt-get update \
    && apt-get install -y --no-install-recommends ffmpeg \
    && rm -rf /var/lib/apt/lists/*
USER app
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "TranscriptionApi.dll"]
