# 07 - Productos Configuración

El catálogo con la configuración sacada del código: **una sección del JSON ligada a una clase tipada que se inyecta, validación que corta el arranque si falta la clave obligatoria, secretos de desarrollo fuera del repositorio, un manejador global de excepciones que traduce cada fallo a su código HTTP y Serilog escribiendo en consola y en fichero**. Todo en **las dos visiones** (Razor Pages y MVC) sobre la misma capa de negocio compartida.

## Descripción

Los temas 20 y 23 dejan la configuración y el registro de errores como piezas sueltas: cada aplicación decide dónde guarda sus valores, cuándo falla si faltan y qué hace con las excepciones. Este ejemplo las monta sobre el catálogo: la sección `App` (mensaje, versión y datos) y la sección `Storage` (ruta, techo y extensiones de las subidas) viven en los `appsettings` y llegan a la vista y al servicio ya convertidas en objetos.

| Pieza | Dónde vive |
|-------|-----------|
| Clase de opciones `AppConfig` | `ProductosWeb.Shared/Config/AppConfig.cs` |
| Clase de opciones `StorageConfig` | `ProductosWeb.Shared/Config/StorageConfig.cs` |
| Ligan y validan al arrancar | `ProductosWeb.Shared/Infrastructures/OptionsConfig.cs` (`AddAppOptions` con `ValidateOnStart`) |
| Servicio con opciones inyectadas | `ProductosWeb.Shared/Services/Storage/StorageService.cs` |
| Manejador global de excepciones | `ProductosWeb.Shared/Middleware/GlobalExceptionHandler.cs` |
| Su registro en el contenedor | `ProductosWeb.Shared/Infrastructures/ExceptionsConfig.cs` (`AddGlobalExceptionHandler`) |
| Visión Razor Pages (puerto 5092) | `ProductosWeb.RazorPages/Pages/Config/` |
| Visión MVC (puerto 5091) | `ProductosWeb.Mvc/Controllers/ConfigController.cs` y `Views/Config/` |
| Tests | `ProductosWeb.Test/Config/AppConfigTests.cs`, `ProductosWeb.Test/Middleware/GlobalExceptionHandlerTests.cs` y el test del servicio de almacenamiento |

## Las vistas del ejemplo

| Vista | MVC | Razor Pages | Qué demuestra |
|-------|-----|-------------|---------------|
| Configuración | `GET /Config` | `GET /Config` | `IOptions`, `IOptionsMonitor`, `IConfiguration` y el entorno activo en una tabla |
| Romper | `GET /Config/Romper` | `GET /Config/Romper` | Excepción sin controlar para medir la página de error |
| Error | `GET /Config/Error` | `GET /Config/Error` | La página genérica que reejecuta el manejador global en producción, con su ErrorId |
| Catálogo, formularios y carrito | igual que el ejemplo 05 | igual que el ejemplo 05 | sin cambios: lo nuevo es la configuración |

## Una sección del JSON, una clase, un objeto

El JSON base define la sección entera y cada entorno redefina solo sus claves:

```json
// appsettings.json              // appsettings.Development.json     // appsettings.Production.json
{ "App": {                       { "App": {                          { "App": {
    "Mensaje": "MENSAJE-BASE",       "Mensaje": "MENSAJE-DEV" }        "Mensaje": "MENSAJE-PROD" }
    "Version": "1.0.0",          }                                     }
    "Datos": "memoria"         }
  }
}
```

En el arranque, `AddAppOptions` liga esa sección a `AppConfig` y el objeto viaja por inyección:

```csharp
builder.Services.Configure<AppConfig>(builder.Configuration.GetSection("App"));
```

La superposición es clave a clave: en Development la vista pinta `MENSAJE-DEV` (gana el fichero del entorno) pero `Version` sigue pintando `1.0.0`, porque esa clave solo existe en el base. La tabla de `/Config` lo enseña fila a fila, y además pinta junto los dos objetos de la misma sección: `IOptions<AppConfig>.Value`, que se crea una vez en el arranque y ya no cambia, e `IOptionsMonitor<AppConfig>.CurrentValue`, que se actualiza solo si editas el JSON mientras la aplicación corre.

**Ejemplo real:** WordPress guarda en `wp-config.php` el nombre de la base de datos, el usuario y la clave; el mismo WordPress arranca en local y en producción cambiando solo ese fichero, sin tocar una línea del programa. Aquí igual: el código no contiene ni un valor, solo la forma de leerlo.

## Validación al arrancar: fail-fast

`OptionsConfig` declara qué tiene que cumplir la configuración y cuándo se comprueba:

```csharp
services.AddOptions<AppConfig>()
    .Validate(config => !string.IsNullOrWhiteSpace(config.Mensaje),
              "App:Mensaje no puede estar vacío: revisa appsettings.json y la variante del entorno.")
    .ValidateOnStart();
```

`ValidateOnStart` ejecuta la validación en el arranque, no en la primera petición. Si borras `App:Mensaje` de los tres `appsettings` y arrancas, la aplicación no llega a escuchar: el `catch` del `Program.cs` escribe `Log.Fatal` con el mensaje claro y el proceso termina con error. La forma rápida de provocarlo sin tocar ficheros es pasar la clave vacía como argumento de arranque, que es la última fuente de la pila y gana a todas:

```bash
dotnet run --project ProductosWeb.Mvc -- --App:Mensaje=
```

La salida muestra `App:Mensaje no puede estar vacío: revisa appsettings.json y la variante del entorno.` seguido de `La aplicación no ha podido arrancar`, y el proceso sale con código distinto de cero sin llegar a escuchar en ningún puerto. La comprobación se hace igual en las dos visiones.

> 📝 **Nota:** `StorageConfig.AllowedExtensions` nace vacía a propósito. El `ConfigurationBinder` añade los índices del JSON (`AllowedExtensions:0`, `AllowedExtensions:1`...) a la lista que ya trae la propiedad, así que con valores por defecto la lista final saldría duplicada: cuatro de la propiedad más cuatro del fichero. Si la sección `Storage` entera falta, la validación avisa al arrancar.

## User Secrets: el secreto que no viaja en el repositorio

En desarrollo, el mensaje puede ganar además un secreto que vive solo en tu equipo:

```bash
dotnet user-secrets set "App:Mensaje" "MENSAJE-SECRETO" --project ProductosWeb.Mvc
dotnet user-secrets list --project ProductosWeb.Mvc
dotnet user-secrets clear --project ProductosWeb.Mvc
```

El mecanismo se carga después de los ficheros y solo en Development. Con el secreto puesto, `/Config` pinta `MENSAJE-SECRETO` por encima del `MENSAJE-DEV`; arrancando en Production el secreto ni siquiera se lee. Los dos proyectos llevan su `UserSecretsId` en el `.csproj`, que es lo que enlaza cada proyecto con su carpeta de secretos.

## Infrastructure: Program.cs por responsabilidads

El cableado vive en clases con métodos de extensión, una por asunto, y el `Program.cs` se reduce a una lista encadenada:

```csharp
builder.Services
    .AddAppOptions(builder.Configuration)   // opciones tipadas + validación
    .AddDatabase(builder.Configuration, builder.Environment)
    .AddServices()
    .AddValidation()
    .AddAntiForgery()
    .AddSessionState(".AspNetCore.Session.Mvc");
```

`StorageService` ya no lee índices sueltos (`configuration["Storage:UploadPath"]`): recibe `IOptions<StorageConfig>` y mira su objeto. La sección se declara una vez, en un sitio, y el servicio no sabe de dónde viene el valor.

## La página de error según el entorno

El mismo fallo, `/Config/Romper`, se cuenta de dos formas, y lo que lo decide es el orden de enganche. Primero va el manejador global, el primero de todos y antes de `UseRouting` para interceptar todo lo que salga de los endpoints; justo detrás, la página que pinta el detalle en desarrollo:

```csharp
app.UseMiddleware<GlobalExceptionHandler>();   // antes de UseRouting

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();           // traza completa con la línea exacta
}
else
{
    app.UseHsts();
}
```

En Development la página de desarrollador está más adentro en el conducto, así que se adelanta: la respuesta `500` contiene `System.NullReferenceException: Excepción deliberada...` con la traza hasta `ConfigController.Romper()`, y el manejador ni llega a ver el fallo.

En Production no hay nadie más. El manejador coge la excepción, le da un `ErrorId` de ocho caracteres, la escribe en el log con Serilog y traduce el tipo de excepción a su código HTTP:

| Excepción | Código HTTP | Mensaje de la respuesta |
|-----------|:-----------:|-------------------------|
| `KeyNotFoundException` | 404 | El mensaje de la propia excepción |
| `BadHttpRequestException` | 400 | El mensaje de la propia excepción |
| Cualquier otra | 500 | `Ha ocurrido un error interno` |

Después limpia el endpoint y reejecuta `/Config/Error` con el mismo contexto: el enrutador se salta el matching si ya hay un endpoint fijado, y sin ese paso volvería a ejecutar la acción que acaba de reventar en lugar de la página de error. Con el endpoint borrado vuelve a resolver la ruta nueva, la vista pinta el aviso genérico y la referencia del incidente, y el código de estado no se pierde, así que `curl` sigue viendo un `500`. Los detalles tampoco se pierden, porque el `ErrorId` que lee el usuario es la misma clave con la que el fallo aparece en `logs/productos-*.log`.

Quien pide JSON se lleva JSON: con la cabecera `Accept: application/json` la respuesta sale con `Content-Type: application/json` y un cuerpo que trae `errorId`, `message` y `timestamp`, que es lo que espera un cliente de API.

📌 **Ejemplo real:** Cuando llamas al soporte de una compañía de telefonía te dan una referencia de ocho caracteres de tu incidencia; con ella el agente encuentra en el servidor todo lo que pasó. El `ErrorId` es exactamente esa referencia.

> 📝 **Nota:** La reejecución y no una redirección es lo que mantiene el `500` en la respuesta: una redirección devolvería un `302` y el código real del fallo quedaría tapado.

> ⚠️ **Advertencia:** El manejador global se engancha antes de `UseRouting`. Si lo pones después, las excepciones del enrutador y de los middlewares previos se te escapan.

## Serilog: consola y libro de cuentas

`Log.Logger` se monta **antes** del `builder` para que un arranque fallido también quede escrito, y el `try/catch/finally` que envuelve todo el programa garantiza que nada se quede en el buffer:

```csharp
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .WriteTo.File("logs/productos-mvc-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog();   // los ILogger<T> no se enteran del cambio
    // ...
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "La aplicación no ha podido arrancar");
    throw;
}
finally
{
    Log.CloseAndFlush();         // obligatorio: vuelca lo que quede en el buffer
}
```

Cada petición del catálogo deja su trazo (`Listando catálogo de productos`) y cada fallo su stack completo en `logs/productos-{fecha}.log`. La consola sigue siendo útil en desarrollo; el fichero es el que sirve en producción, donde nadie mira la consola.

📌 **Ejemplo real:** Un banco no confía en que sus movimientos solo aparezcan en la pantalla del cajero: los registra en un libro de cuentas permanente. La consola es la pantalla, el fichero es el libro.

## Cómo ejecutarlo

```bash
dotnet restore
dotnet build
dotnet run --project ProductosWeb.RazorPages   # http://localhost:5092
dotnet run --project ProductosWeb.Mvc          # http://localhost:5091
```

La raíz de cada visión lleva al catálogo y el menú añade el enlace **Configuración**. La base de datos es un `productos.db` local que en Development se borra y se siembra con cada arranque: siempre partes de los mismos 5 productos.

Para verlo en Production se quita el perfil de arranque, que es el que declara el entorno `Development`, y se fija el puerto, porque sin él la aplicación escucharía en el `5000`, ocupado por otros proyectos:

```bash
dotnet run --project ProductosWeb.Mvc --no-launch-profile -- --urls=http://127.0.0.1:5091
```

`appsettings.Production.json` trae su propia cadena de conexión (`Data Source=productos-produccion.db`), así que arranca sin ningún argumento más. La cadena por defecto no se admite en producción: `DatabaseConfig` prefiere cortar el arranque antes que montar una base de datos que no es la suya. Si borras esa clave y repites el comando, el proceso no llega a escuchar y el log escribe `Falta la cadena de conexión. Configúrala con 'dotnet user-secrets set ...'`.

## Tests

```bash
dotnet test
```

Ciento dos pruebas: las cinco de este ejemplo (la sección App convertida en objeto, la superposición clave a clave, la sección Storage con sus límites, y las dos validaciones fallidas con `OptionsValidationException`), las cinco del manejador global (la traducción a `404` y a `500`, la respuesta en JSON, la reejecución que conserva el código y el caso de respuesta ya iniciada) y las noventa y dos anteriores, que siguen en verde. El servicio de almacenamiento ahora se testea con `Options.Create(...)`, que es exactamente el objeto que la aplicación le inyecta, y el manejador se testea sin levantar el servidor: se le pasa un eslabón del conducto que lanza la excepción y se mira lo que deja en la respuesta.

## Verificación de las dos visiones

Las dos visiones se comprueban con la misma lista: la raíz responde `200` con el catálogo de 5 productos, `/Config` responde `200` pintando `MENSAJE-DEV`, `1.0.0` y `Development`, el enlace del menú lleva a la configuración, `/Config/Romper` devuelve `500` con `NullReferenceException` y su traza en Development, el fichero `logs/productos-*.log` recibe los mensajes de Serilog, el secreto `App:Mensaje = MENSAJE-SECRETO` gana al fichero de desarrollo y se limpia con `clear`, y con la clave pasada vacía como argumento el arranque falla con el mensaje de `ValidateOnStart`. En Production, que arranca sin ningún argumento, `/Config` pinta `MENSAJE-PROD`, `/Config/Romper` devuelve `500` con la página genérica y su `ErrorId`, la misma referencia que aparece en el fichero de log y ninguna línea de traza en la respuesta, y una petición con `Accept: application/json` contesta el error en JSON.

## Errores frecuentes al tocarlo

| Error | Causa |
|-------|-------|
| `A validation exception has occurred` al arrancar | `ValidateOnStart` ha encontrado la configuración obligatoria vacía: lee el mensaje de `Failures` (en .NET 10 se llama así, no `FailureMessages`) y revisa los tres `appsettings` |
| La lista de extensiones sale duplicada | El binder añade los índices del JSON a la lista que ya trae la propiedad: la propiedad debe nacer vacía y la sección debe estar en el `appsettings` |
| `CS9113: el parámetro no está leído` | Un parámetro de constructor primario que no se usa: inyéctalo en la vista o quítalo. En el manejador global el `next` no va en el constructor, porque en `IMiddleware` la cadena llega por `InvokeAsync` |
| El secreto no gana al fichero | Los secretos solo se cargan en Development: arrancando en Production no se leen |
| El log no aparece en `logs/` | `Log.CloseAndFlush()` en el `finally` es lo que vuelca el buffer; sin él los últimos mensajes se pierden |
| `/Config/Error` no se pinta en producción | El manejador reejecuta esa ruta, así que debe existir como endpoint (en MVC, una acción; en Razor Pages, una página), él debe engancharse antes de `UseRouting` y hay que borrar el endpoint con `SetEndpoint(null)` antes de reejecutar: si no, el enrutador se salta el matching y se vuelve a ejecutar la acción que acaba de fallar |
| En Development no aparece el ErrorId | Es el diseño: la página de desarrollador está más adentro en el conducto y se adelanta; el manejador global solo traduce en producción |
| Production no arranca: `Falta la cadena de conexión` | Has borrado la clave `ConnectionStrings:DefaultConnection` del `appsettings.Production.json`: la cadena por defecto no se admite fuera de Development |

## Qué mirar después

- **08-ProductosOptimizacion** — el tema 21: `IMemoryCache`, `OutputCache` con tags y compresión.
