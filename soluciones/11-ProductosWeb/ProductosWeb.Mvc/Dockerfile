# ============================================================
# Dockerfile por fases de la visión MVC (ejemplo 11, tema 25).
# El contexto de construcción es la RAÍZ del ejemplo, no esta
# carpeta: desde ahí se copian el Directory.Packages.props, este
# .csproj y el del proyecto compartido.
# ============================================================

# Etapa 1: compilar. Imagen con el kit completo de .NET.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Directory.Packages.props PRIMERO: centraliza las versiones (CPM).
# Sin él dentro de la imagen, los .csproj no llevan Version= y el
# restore falla con NU1015. Después van los .csproj para que la capa
# de restore solo se repita cuando cambian.
COPY ["Directory.Packages.props", "./"]
COPY ["ProductosWeb.Shared/ProductosWeb.Shared.csproj", "ProductosWeb.Shared/"]
COPY ["ProductosWeb.Mvc/ProductosWeb.Mvc.csproj", "ProductosWeb.Mvc/"]
RUN dotnet restore ProductosWeb.Mvc/ProductosWeb.Mvc.csproj

# El resto del código, y la publicación en modo Release.
COPY . .
RUN dotnet publish ProductosWeb.Mvc/ProductosWeb.Mvc.csproj -c Release -o /app/publish

# Etapa 2: ejecutar. Imagen mínima: sin kit, sin fuentes, sin secretos.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS ejecucion
WORKDIR /app

# La imagen mínima no trae ni curl ni wget, y el sondeo de salud del
# contenedor necesita uno: se instala SOLO curl y se borran las listas.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

# Usuario de sistema, no root: la app solo escribe en /app (logs y uploads).
RUN useradd --create-home --uid 10001 appuser \
    && chown -R appuser:appuser /app
USER appuser

# El contenedor escucha en 8080 por dentro; el puerto del mundo es el
# que publica el compose (-p 5099:8080).
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

# El mismo /health que ya responde 200 en local: es lo que mira el
# orquestador (y el HEALTHCHECK del compose) para saber si estamos vivos.
HEALTHCHECK --interval=10s --timeout=3s --start-period=15s --retries=3 \
    CMD curl -fsS http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "ProductosWeb.Mvc.dll"]
