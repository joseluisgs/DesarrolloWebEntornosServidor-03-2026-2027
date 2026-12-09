# 11 - Productos Web

La misma aplicación de siempre, pero empaquetada para vivir fuera de la máquina: **Dockerfile por fases, compose con PostgreSQL y Redis, sondeo de salud del orquestador y publicación de la imagen**. Todo en **las dos visiones** (Razor Pages y MVC) sobre la misma capa de negocio compartida, con la configuración que decides en cada entorno.

## Descripción

El tema 25 enseña que desplegar no es copiar un binario a un servidor: es decidir dónde viven los datos, cómo llega la configuración, quién comprueba que la aplicación está viva y qué imagen viaja al registro. Este ejemplo parte del catálogo del ejemplo 10 (el que ya tenía sus pruebas) y le monta la infraestructura que faltaba para salir de la máquina.

| Pieza | Dónde vive |
|-------|-----------|
| Dockerfile por fases de cada visión | `ProductosWeb.Mvc/Dockerfile` y `ProductosWeb.RazorPages/Dockerfile` |
| Contexto de construcción limpio | `.dockerignore` en la raíz del ejemplo |
| Orquestación de los cuatro servicios | `docker-compose.yml` |
| Segunda base de datos de PostgreSQL | `postgres/init.sql` |
| Versiones de paquetes centralizadas (CPM) | `Directory.Packages.props` |
| Proveedor de base de datos conmutable | `ProductosWeb.Shared/Infrastructures/DatabaseConfig.cs` |
| Sesión en Redis cuando hay configuración | `ProductosWeb.Shared/Infrastructures/SessionConfig.cs` |
| Flujo de publicación | `.github/workflows/despliegue.yml` |

📌 **Ejemplo real:** Netflix, Instagram o Glovo no publican "el programa": publican una imagen versionada que el servidor arranca igual en desarrollo, en pruebas y en producción. La imagen es el mismo archivo binario en los tres sitios.

## El Dockerfile por fases

Cada visión lleva su propio Dockerfile, y ambos comparten el mismo patrón de dos etapas. La primera usa la imagen con el kit completo para compilar; la segunda parte de la imagen mínima de ejecución, sin kit ni fuentes.

```dockerfile
# Etapa 1: compilar. Imagen con el kit completo de .NET.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Directory.Packages.props PRIMERO: centraliza las versiones (CPM).
COPY ["Directory.Packages.props", "./"]
COPY ["ProductosWeb.Shared/ProductosWeb.Shared.csproj", "ProductosWeb.Shared/"]
COPY ["ProductosWeb.Mvc/ProductosWeb.Mvc.csproj", "ProductosWeb.Mvc/"]
RUN dotnet restore ProductosWeb.Mvc/ProductosWeb.Mvc.csproj

COPY . .
RUN dotnet publish ProductosWeb.Mvc/ProductosWeb.Mvc.csproj -c Release -o /app/publish

# Etapa 2: ejecutar. Imagen mínima: sin kit, sin fuentes, sin secretos.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS ejecucion
```

Hay tres decisiones dentro de esas líneas que conviene mirar despacio:

- **El `Directory.Packages.props` antes que los `.csproj`:** este ejemplo usa gestión centralizada de versiones (CPM), así que los `.csproj` ya no llevan `Version=`. Si el fichero no entra en la imagen, el restore falla con **NU1015**. Es la razón exacta de esa primera línea de copia.
- **La capa de restore separada:** solo se repite cuando cambian los `.csproj`, no con cada línea de código.
- **El `.dockerignore`:** sin él, la construcción sube a la máquina las carpetas `bin/` y `obj/` de los cinco proyectos y cualquier fichero local.

En la etapa de ejecución quedan dos ajustes de seguridad del tema 25.5. El usuario de sistema, que no arranca como administrador:

```dockerfile
RUN useradd --create-home --uid 10001 appuser \
    && chown -R appuser:appuser /app
USER appuser
```

Y el sondeo de salud. La imagen mínima `aspnet:10.0` no trae ni `curl` ni `wget`, y el contenedor necesita uno para responder a su propio healthcheck, así que se instala solo eso:

```dockerfile
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

HEALTHCHECK --interval=10s --timeout=3s --start-period=15s --retries=3 \
    CMD curl -fsS http://localhost:8080/health || exit 1
```

> ⚠️ **Advertencia:** Si el `HEALTHCHECK` no encuentra `curl`, el contenedor queda permanentemente `unhealthy` aunque la aplicación responda perfectamente. El error no está en la app, está en la imagen.

## El compose: cuatro servicios

`docker-compose.yml` levanta la tienda entera de una vez. El nombre del proyecto (`productosweb-11`) aisla sus redes y volúmenes de cualquier otro compose de la máquina:

| Servicio | Imagen | Puerto en el host | Qué guarda |
|----------|--------|-------------------|------------|
| **postgres** | `postgres:17-alpine` | 5450 | Los productos, en el volumen `pgdata` |
| **redis** | `redis:7-alpine` | 6395 | Las sesiones (el carrito), en `redisdata` |
| **app-mvc** | `productosweb-mvc:1.0` | 5099 | La visión de controladores |
| **app-rp** | `productosweb-rp:1.0` | 5104 | La visión de páginas |

El orden de arranque no se improvisa: cada servicio declara su salud y el que depende de él espera a que esté en verde.

```yaml
depends_on:
  postgres:
    condition: service_healthy
  redis:
    condition: service_healthy
healthcheck:
  test: ["CMD", "curl", "-fsS", "http://localhost:8080/health"]
  interval: 10s
  timeout: 3s
  retries: 5
  start_period: 20s
```

Sin esa espera, las aplicaciones arrancarían contra una base de datos que aún no acepta conexiones y morirían en el primer arranque. Con ella, el orquestador solo lanza la app cuando las dos dependencias responden.

Tres detalles más del compose:

- **Puertos distintos del host:** PostgreSQL sale por el 5450 y Redis por el 6395 para no pisar nada que ya corra en la máquina; dentro de la red del compose, las apps lo llaman como `postgres` y `redis`, con sus puertos de siempre.
- **Una base por visión:** `postgres/init.sql` crea `productos_rp` en el primer arranque (el contenedor solo crea la que dice `POSTGRES_DB`). Cada aplicación tiene su esquema, así que los dos arranques simultáneos no se pisan la siembra.
- **Datos en volúmenes:** si el contenedor de la base muere, los datos siguen ahí.

📌 **Ejemplo real:** Es la misma idea que usa cualquier servicio de nube al darte un PostgreSQL: tú te conectas por nombre y puerto, y el motor vive en otro sitio con su propio volumen.

## La configuración por variables de entorno

La imagen es idéntica en todos los entornos; lo que cambia son las variables que recibe al arrancar. El compose las declara para las dos visiones:

```yaml
environment:
  ASPNETCORE_ENVIRONMENT: Production
  Database__Provider: Postgres
  Database__Seed: "true"
  ConnectionStrings__DefaultConnection: "Host=postgres;Port=5432;Database=productos_mvc;..."
  Cache__Redis: "redis:6379"
```

Tres claves gobiernan el comportamiento nuevo:

| Clave | Valor local | Valor en compose | Efecto |
|-------|-------------|------------------|--------|
| **Database:Provider** | `Sqlite` | `Postgres` | Decide el proveedor de Entity Framework Core en `DatabaseConfig` |
| **Database:Seed** | `false` | `true` | Fuera de Development solo siembra cuando la configuración lo pide |
| **Cache:Redis** | vacío | `redis:6379` | Con valor, la sesión vive en Redis; vacío, en memoria del proceso |

`DatabaseConfig` falla rápido si falta lo que el proveedor elegido necesita: sin cadena de PostgreSQL en modo `Postgres`, la aplicación no arranca y el mensaje dice exactamente qué falta. En local, el `dotnet run` de siempre sigue usando su `productos.db` sin tocar nada.

> 💡 **Consejo:** El mismo patrón vale para cualquier variable: `Database__Provider` en el compose es `Database:Provider` en la aplicación, con dos guiones bajos por punto.

## De la imagen al registro

El fichero `.github/workflows/despliegue.yml` recoge el flujo del punto 25.4.2 como material didáctico: dos trabajos encadenados con `needs`, donde el segundo (construir las imágenes) solo empieza si el primero (compilar y probar) termina en verde. Las credenciales del registro aparecen como nombres de secretos, nunca dentro del YAML.

## Cómo ejecutarlo

En local, sin instalar nada más que el SDK, con SQLite como siempre:

```bash
dotnet restore
dotnet build
dotnet run --project ProductosWeb.Mvc          # http://localhost:5099
dotnet run --project ProductosWeb.RazorPages   # http://localhost:5104
```

En contenedores, con la infraestructura completa:

```bash
docker compose up --build    # construye las dos imágenes y levanta los cuatro servicios
docker compose ps            # los cuatro en (healthy)
docker compose down -v       # para y borra los volúmenes
```

La primera construcción tarda: restaura y publica dentro de la imagen. Las siguientes solo repiten las capas que cambiaron.

Para verlo funcionando, abre F12, pestaña Network:

- Pide `/health` en los dos puertos: responde `200` igual dentro del contenedor que en local.
- Añade un producto al carrito y mira en Redis cómo aparece la clave `productos:` con el identificador de la sesión.
- Reinicia el contenedor de la aplicación (`docker compose restart app-mvc`) con el carrito lleno: la sesión sigue ahí, porque no vive en el proceso.

## Cómo se prueban

```bash
dotnet test ProductosWeb.Test        # unitarias + integración, sin servidor
dotnet test ProductosWeb.Test.E2E    # con las dos apps levantadas
```

Ciento sesenta y dos pruebas en `ProductosWeb.Test` (siguen en SQLite, sin dependencia de Docker) y diez de extremo a extremo en `ProductosWeb.Test.E2E`, que escribe contra los puertos reales, ya sea contra `dotnet run` o contra los contenedores:

```text
Correctas! - Con error: 0, Superado: 162, Omitido: 0, Total: 162
Correctas! - Con error: 0, Superado:  10, Omitido: 0, Total:  10
```

## Cómo está montado

```
11-ProductosWeb/
├── ProductosWeb.slnx
├── Directory.Packages.props      # CPM: todas las versiones de paquetes
├── docker-compose.yml            # postgres + redis + las dos visiones
├── .dockerignore                 # qué NO entra en el contexto de build
├── .github/workflows/            # flujo de publicación (25.4.2)
├── postgres/init.sql             # crea la base de la visión Razor Pages
├── ProductosWeb.Shared/          # negocio + Infrastructures/ (Database, Session)
├── ProductosWeb.Mvc/             # visión controladores, puerto 5099, con Dockerfile
├── ProductosWeb.RazorPages/      # visión páginas, puerto 5104, con Dockerfile
├── ProductosWeb.Test/            # unitarias (150) + Integration/ (12)
└── ProductosWeb.Test.E2E/        # Playwright, sin referencias a proyectos
```

## Verificación de las dos visiones

`dotnet build` termina con cero errores y cero advertencias en Debug y en Release, y `dotnet test` da `Total: 162 · OK: 162 · KO: 0`. Con las aplicaciones levantadas en Development, `/health` responde `200` en los dos puertos, la portada pinta el saludo (`Hola` en es-ES, `Hello` en en-US) y el catálogo devuelve **HTTP 200** con sus cinco filas; contra ese mismo entorno, `ProductosWeb.Test.E2E` da `Total: 10 · OK: 10 · KO: 0`.

Levantado el compose, los cuatro servicios aparecen en `(healthy)` y las peticiones responden igual: `/health`, portada y `/Productos` devuelven **HTTP 200** en 5099 y 5104, con seis filas en cada catálogo (las cinco sembradas más el alta que hace Playwright). La evidencia de que los datos están donde deben:

```text
psql -U productos -d productos_mvc -> count: 6
psql -U productos -d productos_rp  -> count: 6
redis-cli dbsize                   -> 2 claves (productos:...)
docker images                      -> productosweb-mvc:1.0 326MB, productosweb-rp:1.0 326MB
```

Las aplicaciones corren como `uid=10001(appuser)` en entorno `Hosting environment: Production`, `/Config` pinta `MENSAJE-PROD` y una ruta rota (`/Config/Romper`) devuelve **HTTP 500** con la página genérica, sin traza en el HTML: la traza solo aparece en los registros del contenedor.

## Errores frecuentes al tocarlo

| Error | Causa |
|-------|-------|
| **NU1015** durante la construcción de la imagen | Falta copiar `Directory.Packages.props` antes del restore: los `.csproj` ya no llevan `Version=` |
| El contenedor queda `unhealthy` | La imagen mínima no trae `curl`: hay que instalarlo en la etapa de ejecución |
| La app arranca y muere con error de conexión | El compose no espera a que la base esté sana: revisa `depends_on` con `condition: service_healthy` |
| `column "nombre" does not exist` al consultar la base | PostgreSQL distingue mayúsculas: la columna real es `Nombre` |
| Las dos visiones comparten datos en Postgres | Cada una necesita su propia base: `productos_mvc` y `productos_rp`, con `init.sql` creando la segunda |
| El carrito se vacía al reiniciar el contenedor | No se configuró `Cache:Redis`: sin esa variable la sesión vive en memoria del proceso |
| Puerto ocupado al levantar | Algo más escucha en 5099, 5104, 5450 o 6395: `docker compose down` limpia el stack, o cambia el puerto del host |
| La construcción sube cientos de megas | Falta el `.dockerignore`: sin él entran `bin/`, `obj/` y los ficheros locales |

## Qué mirar después

- **25.7. Reto: el despliegue de la tienda de Funkos** — llevar esta misma receta a tu proyecto con Docker, compose y publicación de la imagen.
- **26. Resumen y conclusiones** — el mapa de la unidad entera.
