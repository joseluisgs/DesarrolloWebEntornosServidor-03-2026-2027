# 10 - Productos Testing

La misma aplicación de siempre con su batería de pruebas al lado: **pruebas unitarias con NUnit y FluentAssertions, pruebas de integración que montan la aplicación entera con `WebApplicationFactory` y pruebas de página con Playwright abriendo Chromium contra los puertos reales**. Todo en **las dos visiones** (Razor Pages y MVC) sobre la misma capa de negocio compartida.

## Descripción

El tema 24 enseña que probar no es dar al botón de ejecutar y mirar que no salga rojo: es decidir qué capa se comprueba, escribir una prueba por comportamiento y leer el resumen en una línea. Este ejemplo parte del catálogo del ejemplo 09 y le añade los dos proyectos de pruebas que faltaban: el de integración, dentro de `ProductosWeb.Test`, y el de extremo a extremo, `ProductosWeb.Test.E2E`.

| Pieza | Dónde vive |
|-------|-----------|
| Pirámide de pruebas: unitarias, integración y de página | `ProductosWeb.Test` y `ProductosWeb.Test.E2E` |
| Pruebas de integración de MVC | `ProductosWeb.Test/Integration/MvcIntegrationTests.cs` |
| Pruebas de integración de Razor Pages | `ProductosWeb.Test/Integration/PagesIntegrationTests.cs` |
| Pruebas de página con Playwright | `ProductosWeb.Test.E2E/Mvc/` y `ProductosWeb.Test.E2E/Pages/` |
| Enlazador decimal propio | `ProductosWeb.Shared/Binders/DecimalModelBinder.cs` y `DecimalModelBinderProvider.cs` |
| Registro del enlazador en las dos visiones | `ProductosWeb.Shared/Infrastructures/MvcConfig.cs` |
| Base de datos temporal por fábrica | `UseSetting("ConnectionStrings:DefaultConnection", …)` en el `WithWebHostBuilder` de cada fixture |

## Las tres capas de la pirámide

Cada capa compra una cosa distinta, y ninguna sustituye a la anterior:

| Capa | Qué monta | Cuánto tarda | Cuántas hay |
|------|-----------|--------------|-------------|
| **Unitaria** | Solo la clase que se prueba, con dobles de test para lo demás | Milisegundos | 150 |
| **Integración** | La aplicación completa en memoria, con `WebApplicationFactory` | Segundos | 12 |
| **De página (E2E)** | Navegador real contra la aplicación en su puerto | Segundos, con navegador | 10 |

📌 **Ejemplo real:** Un banco prueba primero la función que calcula una cuota (unitaria), después el formulario completo que la pide (integración) y al final el recorrido del cliente por la web con el navegador abierto (E2E). Las tres miran lo mismo desde alturas distintas.

## Las pruebas de integración: la aplicación entera en memoria

`WebApplicationFactory<TEntryPoint>` arranca la aplicación real sin puerto: enrutado, middlewares, servicios, base de datos y vistas, y la peticiona con un `HttpClient`. El parámetro es un tipo público del ensamblado de arranque, y aquí hay un detalle que decide el diseño: las dos visiones compilan a dos ensamblados distintos, pero en un proyecto de pruebas los dos `Program` globales chocarían (`CS0433`). En lugar de declarar un `Program` parcial en cada app, cada fixture usa un tipo propio de su ensamblado:

```csharp
// MVC: cualquier tipo público del ensamblado de arranque vale
_fabrica = new WebApplicationFactory<PortadaController>()...

// Razor Pages
_fabrica = new WebApplicationFactory<IndexModel>()...
```

Cada fixture trabaja sobre su propia base de datos temporal, así que los dos comparten proceso de test sin pisarse los datos:

```csharp
_rutaBaseDeDatos = Path.Combine(
    Path.GetTempPath(), $"productos-integracion-mvc-{Guid.NewGuid():N}.db");

_fabrica = new WebApplicationFactory<PortadaController>().WithWebHostBuilder(builder =>
    builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={_rutaBaseDeDatos}"));
```

La configuración de la fábrica manda sobre `appsettings`, el seeder siembra el catálogo en ese fichero y, en el `OneTimeTearDown`, `SqliteConnection.ClearAllPools()` suelta las conexiones antes de borrar el archivo.

Las seis pruebas de cada visión cubren lo que un navegador no mira tan rápido:

| Prueba | Qué comprueba |
|--------|---------------|
| `Portada_Responde200_MuestraElSaludo` | Que la vista se pinta de verdad |
| `Catalogo_Responde200_EnseñaLaTablaDeProductos` | Que el listado devuelve su tabla con filas |
| `AnadirAlCarrito_SinTokenAntifalsificacion_Devuelve400` | El aviso anti-forgery del tema 15 |
| `Crear_ConDatosInvalidos_DevuelveElResumenDeErrores` | Las dos capas de validación llegan al `ModelState` |
| `Crear_ConPrecioEnPunto_CreaElProductoConElPrecioCorrecto` | El enlazador decimal y el Post-Redirect-Get |
| `BaseDeDatosTemporal_LaFabricaUsaSuPropioFichero` | Que el fixture no toca la base de la aplicación |

> ⚠️ **Advertencia:** Un POST de formulario sin el campo oculto `__RequestVerificationToken` devuelve **HTTP 400**, no un error 500 ni una vista. Es el anti-forgery haciendo su trabajo: quien escribe un cliente a mano tiene que pedir primero el formulario, sacar el token con un `Regex` y devolverlo en el POST, que es exactamente lo que hace el helper `ExtraerToken` de los dos fixtures.

## El decimal: la trampa de la cultura

El tema 24 avisa de ella con un ejemplo concreto: en un equipo en español, `decimal.Parse("3.50")` devuelve `350`, porque ahí el punto separa los miles. El enlace por defecto de MVC lee el valor con `CultureInfo.CurrentCulture`, así que el precio del formulario se corrompería según el equipo desde el que se pruebe.

La solución es un enlazador propio que normaliza la coma a punto y parsea siempre con la cultura invariable:

```csharp
if (value.Contains(','))
{
    value = value.Replace(',', '.');
}

if (decimal.TryParse(value, estilos, CultureInfo.InvariantCulture, out var resultado))
{
    bindingContext.Result = ModelBindingResult.Success(resultado);
}
```

El proveedor decide a quién le toca, y se inserta el primero de la lista para que gane al enlace por defecto en toda propiedad `decimal` o `decimal?`:

```csharp
private static void RegistraEnlazadorDecimal(MvcOptions opciones) =>
    opciones.ModelBinderProviders.Insert(0, new DecimalModelBinderProvider());
```

Con eso, `3,50` y `3.50` llegan al servidor como `3.50m` en cualquier equipo, y las pruebas de integración y de página envían `3.50` a propósito para que nadie rompa la regla sin enterarse.

> 💡 **Consejo:** El registro va en `MvcConfig`, con `services.Configure<MvcOptions>`, y vale para controladores y páginas a la vez: los dos leen las mismas `MvcOptions`.

📌 **Ejemplo real:** Cualquier formulario de compra europeo acepta coma y punto en el campo de precio; el que decide cuál es la coma es el servidor, no el teclado de quien lo rellena.

## Las pruebas de página con Playwright

`ProductosWeb.Test.E2E` no referencia ningún proyecto de la solución: escribe contra la aplicación corriendo en su puerto. Cada visión tiene su suite con cinco pruebas (portada, catálogo, alta completa, carrito y 404), y cada prueba trabaja con su propio contexto de navegador, sin cookies de las otras.

Antes de nada hay que instalar el navegador una sola vez, con el script que el paquete `Microsoft.Playwright` saca a la salida del proyecto:

```bash
pwsh ProductosWeb.Test.E2E/bin/Debug/net10.0/playwright.ps1 install chromium
# en Windows sin PowerShell 7: powershell -File ... el mismo script
```

El orden de ejecución importa: primero se levanta la aplicación y después se lanza `dotnet test`, porque los tests abren `http://localhost:5097` y `http://localhost:5098` con `Page.GotoAsync`.

```bash
dotnet run --project ProductosWeb.Mvc        # terminal 1
dotnet run --project ProductosWeb.RazorPages # terminal 2
dotnet test ProductosWeb.Test.E2E            # terminal 3
```

La prueba de alta rellena el formulario con un nombre único, escribe `3.50` en el precio, pulsa Guardar y espera el aterrizaje en el catálogo (`WaitForURLAsync("**/Productos")`); después comprueba el aviso de éxito, la fila nueva y el precio con `new Regex("3[.,]50")`, porque el importe pintado en la tabla depende de la cultura de la petición: coma en es-ES, punto en en-US. El precio correcto es `3,50`; si el enlazador se cayera a la cultura del equipo, la tabla enseñaría `350` y la prueba se pondría roja.

## Cómo ejecutarlo

```bash
dotnet restore
dotnet build
dotnet run --project ProductosWeb.Mvc          # http://localhost:5097
dotnet run --project ProductosWeb.RazorPages   # http://localhost:5098
```

La raíz de cada visión lleva a la portada y el menú añade el conmutador de idioma heredado del ejemplo 09. La base de datos es un `productos.db` local que en Development se borra y se siembra con cada arranque: siempre partes de los mismos 5 productos.

Para verlo funcionando, abre F12, pestaña Network:

- Pide `/Productos` tres veces con el mismo tarjetero: la caché de salida responde MISS, HIT y HIT.
- Abre `/Productos/Crear`, escribe un precio con coma y otro con punto en dos altas distintas: las dos llegan igual al servidor.
- Manda un POST a `/Carrito/Anadir/1` sin token (con curl) y mira el **HTTP 400**.

Para verlo en Production se quita el perfil de arranque y se fija el puerto:

```bash
ASPNETCORE_ENVIRONMENT=Production dotnet run --project ProductosWeb.Mvc -c Release --no-launch-profile --urls http://localhost:5097
```

El arranque en Production responde igual: `/health` devuelve `200` y `/Config` pinta `MENSAJE-PROD`.

## Cómo se prueban

```bash
dotnet test ProductosWeb.Test        # unitarias + integración, sin servidor
dotnet test ProductosWeb.Test.E2E    # con las dos apps levantadas
```

Ciento sesenta y dos pruebas en `ProductosWeb.Test` (las ciento cincuenta anteriores, más las doce de integración) y diez de extremo a extremo en `ProductosWeb.Test.E2E`, con un resumen por proyecto:

```text
Correctas! - Con error: 0, Superado: 162, Omitido: 0, Total: 162
Correctas! - Con error: 0, Superado:  10, Omitido: 0, Total:  10
```

Para mirar una sola prueba, el filtro por nombre completo:

```bash
dotnet test ProductosWeb.Test --filter "FullyQualifiedName~Integration"
```

## Cómo está montado

```
10-ProductosTesting/
├── ProductosWeb.slnx
├── ProductosWeb.Shared/          # negocio + Binder/ (DecimalModelBinder) + Infrastructures/
├── ProductosWeb.Mvc/             # visión controladores, puerto 5097
├── ProductosWeb.RazorPages/      # visión páginas, puerto 5098
├── ProductosWeb.Test/            # unitarias (150) + Integration/ (12)
└── ProductosWeb.Test.E2E/        # Playwright, sin referencias a proyectos
    ├── Mvc/MvcPlaywrightTests.cs
    └── Pages/PagesPlaywrightTests.cs
```

`ProductosWeb.Test` trae `Microsoft.AspNetCore.Mvc.Testing`, que añade además `MvcTestingAppManifest.json` y los `.deps.json` de las dos aplicaciones a la salida de pruebas: sin esos dos ficheros la fábrica no encuentra el manifiesto y lanza `MissingManifestResourceException`. `ProductosWeb.Test.E2E` lleva los paquetes del tema 24 (NUnit 4.3.2, FluentAssertions 6.12.2, Microsoft.Playwright 1.54.0 y los adaptadores) y ningún `ProjectReference`, porque contra la aplicación corriendo no hace falta compilarla dentro del test.

## Verificación de las dos visiones

Las dos visiones se comprueban con la misma lista. `dotnet build` termina con cero errores y cero advertencias en Debug y en Release, y `dotnet test` da `Total: 162 · OK: 162 · KO: 0`; con las aplicaciones levantadas, `ProductosWeb.Test.E2E` da `Total: 10 · OK: 10 · KO: 0`.

En Development, `/health` responde `200` en los dos puertos, la portada pinta el saludo (`?lang=es-ES` y `?lang=en-US`), el catálogo enseña su tabla con las cinco filas sembradas y un `curl` a `/Productos` devuelve **HTTP 200**. Los flujos de Playwright se ven en los registros de cada servidor: `POST /Productos/Crear - 302` seguido de `GET /Productos - 200`, `POST /Carrito/Anadir/3 - 302` seguido de `GET /Carrito - 200` y `GET /ruta-que-no-existe - 404`, en las dos visiones.

En Production, ambas visiones arrancan con `Hosting environment: Production`, `/health` responde `200`, la portada pinta `200` y `/Config` muestra `MENSAJE-PROD` sin rastro de `MENSAJE-DEV`, lo que confirma que no se está probando contra un servidor de desarrollo parado.

## Errores frecuentes al tocarlo

| Error | Causa |
|-------|-------|
| Las pruebas E2E fallan con error de conexión | No hay ninguna aplicación levantada en 5097/5098: hay que lanzar primero `dotnet run` y después `dotnet test` |
| Playwright no encuentra el navegador | No se instaló con `playwright.ps1 install chromium`, o se instaló con otra versión del paquete |
| `MissingManifestResourceException` al montar la fábrica | Falta `Microsoft.AspNetCore.Mvc.Testing` en el proyecto de pruebas: es quien copia el manifiesto y los `.deps.json` a la salida |
| `CS0433` con dos clases `Program` globales | Se declaró `public partial class Program` en las dos visiones; usa un tipo público propio de cada ensamblado como `TEntryPoint` |
| El POST devuelve **400** en las pruebas de integración | Falta el token antifalsificación: pide el formulario y sácalo con `ExtraerToken` antes de mandarlo |
| El precio llega multiplicado por cien (`3.50` → `350`) | El enlace por defecto lee con la cultura del equipo: comprueba que `DecimalModelBinderProvider` está insertado en `MvcOptions.ModelBinderProviders` |
| La prueba de integración no ve el producto recién dado de alta | Comparas el HTML sin descodificar: Razor escribe `ó` como `&#xF3;`, hay que llamar a `WebUtility.HtmlDecode` antes de `Contain` |
| El `OneTimeTearDown` falla al borrar la base temporal | El pool de SQLite aún tiene conexiones abiertas: `SqliteConnection.ClearAllPools()` antes de `File.Delete` |

## Qué mirar después

- **11-ProductosWeb** — el tema 25: contenedores, caché con Redis y PostgreSQL con Entity Framework Core.
