FROM mcr.microsoft.com/dotnet/sdk:6.0 AS build
WORKDIR /src

COPY InfoTrack.Presentacion/InfoTrack.Presentacion.csproj InfoTrack.Presentacion/
COPY InfoTrack.Aplicacion/InfoTrack.Aplicacion.csproj InfoTrack.Aplicacion/
COPY InfoTrack.Dominio/InfoTrack.Dominio.csproj InfoTrack.Dominio/
COPY InfoTrack.Infraestructura/InfoTrack.Infraestructura.csproj InfoTrack.Infraestructura/
COPY InfoTrack.Utilities/InfoTrack.Utilities.csproj InfoTrack.Utilities/

RUN dotnet restore InfoTrack.Presentacion/InfoTrack.Presentacion.csproj

COPY . .
WORKDIR /src/InfoTrack.Presentacion
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:6.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
RUN test -f appsettings.json || printf '{\n  "ConnectionStrings": { "InfoTrackConnection": "" }\n}\n' > appsettings.json

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production

EXPOSE 8080

ENTRYPOINT ["dotnet", "InfoTrack.Presentacion.dll"]
