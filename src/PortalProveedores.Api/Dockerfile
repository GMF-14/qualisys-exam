# syntax=docker/dockerfile:1
# Imagen de la API del Portal de Proveedores.
# Se construye desde la raíz del repositorio:
#   docker build -f src/PortalProveedores.Api/Dockerfile .

# ---------- Etapa 1: compilación ----------
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Primero solo los archivos de proyecto: mientras no cambien las dependencias,
# Docker reutiliza la capa del "restore" y las reconstrucciones son mucho más rápidas.
COPY Directory.Build.props ./
COPY src/PortalProveedores.Domain/PortalProveedores.Domain.csproj src/PortalProveedores.Domain/
COPY src/PortalProveedores.Application/PortalProveedores.Application.csproj src/PortalProveedores.Application/
COPY src/PortalProveedores.Infrastructure/PortalProveedores.Infrastructure.csproj src/PortalProveedores.Infrastructure/
COPY src/PortalProveedores.Api/PortalProveedores.Api.csproj src/PortalProveedores.Api/
RUN dotnet restore src/PortalProveedores.Api/PortalProveedores.Api.csproj

COPY src/ src/
RUN dotnet publish src/PortalProveedores.Api/PortalProveedores.Api.csproj \
    -c Release --no-restore -o /app/publish /p:UseAppHost=false

# ---------- Etapa 2: ejecución ----------
# La imagen aspnet solo trae el runtime (sin SDK), lo que reduce tamaño y superficie de ataque.
# Incluye los datos de zonas horarias (tzdata), necesarios para resolver America/Hermosillo.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Carpeta de la bitácora de errores, propiedad del usuario sin privilegios que ejecuta la API.
RUN mkdir -p /app/logs && chown "$APP_UID:$APP_UID" /app/logs

COPY --from=build /app/publish .

# Se ejecuta como usuario no root ("app", definido por la imagen base).
USER $APP_UID

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "PortalProveedores.Api.dll"]
