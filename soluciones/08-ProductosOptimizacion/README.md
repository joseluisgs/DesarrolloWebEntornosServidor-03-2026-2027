# 08 - Productos Optimización

El catálogo con las tres palancas del tema 21: **caché en memoria que ejecuta un cálculo caro una sola vez, caché de salida que devuelve la respuesta entera sin llegar a la vista, invalidación por etiqueta que vacía el listado en el momento exacto en que cambia, compresión Brotli/gzip que reduce el HTML a una quinta parte y un health check que dice si la aplicación está viva**. Todo en **las dos visiones** (Razor Pages y MVC) sobre la misma capa de negocio compartida.

## Descripción

El tema 21 enseña a ir más rápido sin cambiar lo que la aplicación hace: si el resultado es el mismo, ¿por qué repetir el trabajo? Este ejemplo monta las técnicas sobre el catálogo y las deja vistas en una página nueva, la de rendimiento, donde los números hablan solos.

| Pieza | Dónde vive |
|-------|-----------|
| Registro de `IMemoryCache` | `ProductosWeb.Shared/Infrastructures/CacheConfig.cs` |
| Cálculo caro con caducidad | `ProductosWeb.Shared/Services/Stats/StatsService.cs` |
| Política nombrada `productos` | `ProductosWeb.Shared/Infrastructures/OutputCacheConfig.cs` |
| Compresión Brotli y gzip | `ProductosWeb.Shared/Infrastructures/CompressionConfig.cs` |
| Invalidación tras las escrituras | `ProductosController.cs` y `CrearModel.cs` con sus hermanos, en las dos visiones |
| Aviso de TempData compatible con la caché | `Views/Productos/Index.cshtml` y `Pages/Productos/Index.cshtml` |
| Página de rendimiento | `RendimientoController.cs` con `Views/Rendimiento/` y `Pages/Rendimiento/` |
| Health check | `Program.cs` (`AddHealthChecks` y `MapHealthChecks("/health")`) |
| Tests | `ProductosWeb.Test/Config/OutputCacheConfigTests.cs`, `CacheConfigTests.cs`, `CompressionConfigTests.cs` y `Services/StatsServiceTests.cs` |

## Las vistas del ejemplo

| Vista | MVC | Razor Pages | Qué demuestra |
|-------|-----|-------------|---------------|
| Catálogo | `GET /Productos` | `GET /Productos` | La política `productos`: MISS la primera vez, HIT con `Age` después, vaciado al instante al escribir |
| Rendimiento | `GET /Rendimiento` | `GET /Rendimiento` | La línea de estadísticas: las peticiones suben y los cálculos no |
| Alta, edición y borrado | igual que el ejemplo 07 | igual que el ejemplo 07 | más la invalidación de la etiqueta `productos` tras cada escritura |
| Configuración, errores y carrito | igual que el ejemplo 07 | igual que el ejemplo 07 | sin cambios |

## Caché en memoria: un cálculo, dos peticiones

`CacheConfig` registra `IMemoryCache`, un almacén clave-valor dentro del proceso que se consulta en nanosegundos. Quien lo aprovecha es `StatsService`: un cálculo simulado de doscientos milisegundos que solo se ejecuta cuando la clave no está, y un contador de peticiones que vive fuera de la caché y por eso sube siempre.

```csharp
var peticion = Interlocked.Increment(ref _peticiones);

var calculos = await cache.GetOrCreateAsync(CacheKey, async entrada =>
{
    entrada.AbsoluteExpirationRelativeToNow = Caducidad;   // 10 segundos
    await Task.Delay(DuracionCalculo);                     // el "cálculo lento"
    return Interlocked.Increment(ref _calculos);
});

return $"peticion {peticion} | calculos: {calculos} | valor: calculo {calculos}";
```

La página `GET /Rendimiento` pinta esa línea tal cual. La primera visita tarda unos doscientos cuarenta milisegundos y escribe `peticion 1 | calculos: 1`; recargar con F5 escribe `peticion 2 | calculos: 1` en menos de dos milisegundos. El número de peticiones es el reloj de la página y el de cálculos es la prueba: dos visitas, un solo trabajo.

📌 **Ejemplo real:** Instagram muestra el contador de "me gusta" de una publicación con un valor que el servidor refresca cada pocos segundos: millones de lecturas leen el mismo número ya calculado y el recuento real solo se repite cuando la caché caduca.

> 📝 **Nota:** La caducidad no es un adorno. Un valor sin fecha de consumo preferente se quedaría para siempre y la primera vez que el mundo cambiara la caché empezaría a enseñar mentiras: aquí caduca a los diez segundos y el siguiente visitante obtiene un valor fresco.

> 💡 **Consejo:** `GetOrCreateAsync` es la puerta de entrada: si la clave está, devuelve el valor guardado sin ejecutar el delegado; si no está, ejecuta el delegado una sola vez aunque lleguen veinte peticiones a la vez.

## Caché de salida: la respuesta entera sin ejecutarla

La caché de salida va un paso más allá: no guarda un valor, guarda la respuesta completa y la devuelve sin ejecutar la acción ni pintar la vista. `OutputCacheConfig` declara la política nombrada `productos`:

```csharp
services.AddOutputCache(options =>
{
    options.AddPolicy(Etiqueta, politica => politica
        .Expire(TimeSpan.FromSeconds(SegundosCaducidad))   // 60 segundos
        .Tag(Etiqueta)                                     // "productos"
        .SetVaryByHeader(new[] { "Cookie" }));
});
```

La acción o la página del listado la lleva encima, en las dos visiones:

```csharp
[HttpGet]
[OutputCache(PolicyName = "productos")]
public async Task<IActionResult> Index()
```

El resultado se ve en la red. Con la tarjeta de cookies del navegador, la primera petición tarda unos ciento sesenta milisegundos y no trae `Age`; la segunda responde en menos de dos milisegundos con `Age: 0` en la cabecera. En los logs de Serilog el par es igual de claro: `The response has been cached` la primera y `Serving response from cache` las demás.

📌 **Ejemplo real:** YouTube sirve la ficha de los vídeos más vistos desde el HTML ya montado: si un vídeo acumula millones de visitas, la mayoría de esas visitas no llega ni a pasar por el motor de plantillas.

La variación por la cabecera `Cookie` es lo que hace aceptable cachear este listado en concreto: la página lleva el contador del carrito, los tokens anti-forgery de sus formularios y la preferencia de vista, todo dato por navegador. Sin esa variación, el segundo visitante se serviría la respuesta que era del primero. El resto de la protección viene de la política por defecto que la política nombrada lleva dentro: solo peticiones GET o HEAD, solo código 200, nada de usuarios identificados y ninguna respuesta que fije cookies.

> 📝 **Nota:** No existe la cabecera `X-Cache`: `Age` es la única marca de HIT, y significa los segundos que la respuesta lleva guardada. Si la segunda petición no trae `Age`, la primera no se llegó a guardar.

> 📝 **Nota:** El listado muestra `Cache-Control: no-cache, no-store` porque sus formularios generan tokens anti-forgery y el servicio de anti-forgery pone esa cabecera a propósito. No estorba: la caché de salida solo mira el `Set-Cookie`, el código de estado y si había usuario identificado; el `Age` de la segunda petición lo demuestra.

## Invalidación por etiqueta tras cada escritura

Una caché que no se vacía es un error con retraso. Toda respuesta de catálogo lleva la etiqueta `productos` y cada escritura que cambia datos la vacía con `IOutputCacheStore.EvictByTagAsync`, en las dos visiones:

| Escritura | Quién vacía la etiqueta | Qué se ve después |
|-----------|------------------------|--------------------|
| Crear producto válido | `Crear` en MVC y `OnPostAsync` en Razor Pages | el listado repinta con la fila nueva |
| Editar producto válido | la acción o página de edición | los datos nuevos aparecen a la primera |
| Eliminar un producto existente | la acción o página de borrado | la fila desaparece sin esperar a la caducidad |
| Formulario inválido | nadie | la caché sigue viva: la respuesta guardada sigue siendo cierta |

```csharp
await cacheSalida.EvictByTagAsync("productos", default);
```

La comprobación en vivo: el listado cacheado muestra cinco filas, se da de alta un producto con el formulario y la siguiente petición muestra seis con el aviso de TempData encima, sin esperar a los sesenta segundos. Los tests cubren las dos caras: el alta correcta vacía la etiqueta y el formulario rechazado ni la toca.

📌 **Ejemplo real:** Amazon no vacía todas sus cachés cuando baja el precio de un auricular: solo las páginas que llevan ese producto marcado. Las etiquetas son ese marcador.

> ⚠️ **Advertencia:** La etiqueta que vacías y la etiqueta que declara la política tienen que ser la misma cadena. Si escribas `producto` en un sitio y `productos` en el otro, el listado seguirá enseñando datos viejos hasta que caduque y nadie dará con el motivo.

## El aviso de TempData y la caché de salida

Aquí se cruzan dos lecciones de puntos distintos, la caché y el TempData, y las dos tienen razón. Leer `TempData["Exito"]` en una vista cacheada obliga a guardarlo al terminar la petición, y guardarlo fija o borra la cookie de mensajes: la respuesta sale con `Set-Cookie`, y la política por defecto rechaza guardar cualquier respuesta que fije cookies. La consecuencia es silenciosa: el listado se pinta bien pero jamás entra en la caché.

La solución está en las dos vistas de listado y es una comprobación previa: solo se toca TempData si la petición ya trae la cookie de mensajes.

```razor
@if (Context.Request.Cookies.ContainsKey(CookieTempDataProvider.CookieName))
{
    if (TempData["Exito"] is string exito)
    {
        <div class="aviso aviso--ok" data-testid="mensaje-exito">@exito</div>
    }
}
```

Quien acaba de crear un producto llega con la cookie, ve su aviso y esa respuesta, que es la correcta, no se guarda. La petición siguiente llega sin cookie, no genera ningún `Set-Cookie`, se guarda y a partir de ahí todo son HIT. Una petición limpia sin la guarda ni siquiera intenta leer TempData.

📌 **Ejemplo real:** El aviso de confirmación que Gmail muestra tras archivar un correo es de un solo uso: se enseña una vez y desaparece. Aquí igual: el mensaje se muestra en la petición que lo trae y la caché solo guarda las peticiones limpias que vienen detrás.

> ⚠️ **Advertencia:** Si quitas la guarda para simplificar, el log empezará a escribir `The response could not be cached for this request` en cada petición del listado y la segunda petición tardará lo mismo que la primera. Ese mensaje es el síntoma exacto de una respuesta con `Set-Cookie`.

## Compresión: Brotli y gzip

`CompressionConfig` declara los dos proveedores con nivel `Fastest` y habilita la compresión en HTTPS, que el framework deja apagada por defecto. El middleware se engancha lo más arriba del conducto, así que comprima incluso lo que sirve la caché de salida.

La medición con `Accept-Encoding: gzip, br` es la más visible de todas: el listado baja de 15 735 a 2 486 bytes, un 84,2 % menos, con `Content-Encoding: br` y `Vary: Accept-Encoding` en la respuesta. El navegador lo deshace en cuanto llega y el usuario no nota la diferencia.

📌 **Ejemplo real:** Netflix, Instagram o Google sirven sus páginas con Brotli: el proveedor de red factura muchos menos bytes y la página llega antes, mientras el navegador reconstruye el texto original en milisegundos.

> 💡 **Consejo:** El nivel `Fastest` es el apropiado en una web viva: con casi el mismo ahorro que el máximo, el servidor no se queda cosiendo mientras la red espera.

## El health check: el pulso de la aplicación

`AddHealthChecks` en el contenedor y `MapHealthChecks("/health")` al final del conducto dejan un endpoint mínimo que contesta `200` mientras la aplicación esté viva y `503` cuando no lo esté. Responde en ambos casos sin tocar base de datos ni caché, y sus cabeceras (`no-store, no-cache` con `Expires` de 1970) son las suyas propias, distintas de las del listado.

```bash
curl -i http://localhost:5093/health
```

📌 **Ejemplo real:** Docker o Kubernetes preguntan periódicamente por `/health`: si la respuesta no es 200, reinician el contenedor sin esperar a que alguien se queje de que la web está caída.

## El orden del conducto

Las técnicas de este ejemplo solo funcionan en su sitio exacto, y el `Program.cs` lo documenta paso a paso:

```csharp
app.UseResponseCompressionConfig();        // lo más arriba: comprima hasta lo de la caché
app.UseMiddleware<GlobalExceptionHandler>();
// ...
app.UseRouting();                          // aquí ya se sabe el endpoint de cada petición
app.UseOutputCacheConfig();                // después del enrutador y fuera de la sesión
app.UseSession();                          // su cookie debe verse antes de decidir
app.MapControllerRoute(/* ... */);
app.MapHealthChecks("/health");
```

La caché de salida va después de `UseRouting` porque solo así conoce el endpoint que va a servir, y va fuera de la sesión a propósito: si la sesión estuviera por dentro, su cookie se escribiría cuando la respuesta ya hubiera pasado por la caché y la política no podría detectarla. La compresión va la primera para que también salga comprimido lo que venga de la caché.

## Cómo ejecutarlo

```bash
dotnet restore
dotnet build
dotnet run --project ProductosWeb.RazorPages   # http://localhost:5094
dotnet run --project ProductosWeb.Mvc          # http://localhost:5093
```

La raíz de cada visión lleva al catálogo y el menú añade el enlace **Rendimiento**. La base de datos es un `productos.db` local que en Development se borra y se siembra con cada arranque: siempre partes de los mismos 5 productos.

Para ver la caché en marcha, abre F12, pestaña Network, y pide `/Productos` dos veces: la primera no trae `Age` y la segunda sí. Recarga la página de rendimiento con F5 y mira la línea de estadísticas. Para probar la invalidación, crea un producto desde el catálogo y observa que la fila nueva aparece a la primera.

Para verlo en Production se quita el perfil de arranque y se fija el puerto:

```bash
dotnet run --project ProductosWeb.Mvc --no-launch-profile -- --urls=http://127.0.0.1:5093
```

`appsettings.Production.json` trae su propia cadena de conexión (`Data Source=productos-produccion.db`), así que arranca sin ningún argumento más, y `/Config` pinta `MENSAJE-PROD`. La caché de salida funciona igual en Production: la segunda petición del listado también sale con `Age`.

## Tests

```bash
dotnet test
```

Ciento veintidós pruebas: las veinte nuevas de este ejemplo, más las ciento dos anteriores, que siguen en verde. Las nuevas se reparten en cuatro frentes: las seis de la política de caché de salida, montadas contra el conducto real con `UseOutputCacheConfig` y un terminal que cuenta las peticiones que llegan hasta él; las cuatro del servicio de estadísticas, que comprueban que el cálculo solo se repite cuando la caducidad lo permite; las dos de la compresión y la del registro de la caché en memoria; y las siete de invalidación por etiqueta de los formularios de alta, edición y borrado en las dos visiones, que distinguen el formulario válido, que vacía la etiqueta, del rechazado, que ni la toca.

La política no se testea consultando un proveedor de políticas: en .NET 10 la resuelve el propio middleware en cada petición. Por eso `OutputCacheConfigTests` monta `ApplicationBuilder` con `UseOutputCacheConfig`, fija un endpoint con `OutputCacheAttribute { PolicyName = "productos" }` y observa dos cosas: si la segunda respuesta trae `Age` y cuántas peticiones llegaron al final. Si la caché hace su trabajo, solo llega una.

## Verificación de las dos visiones

Las dos visiones se comprueban con la misma lista. `dotnet build` termina con cero errores y cero advertencias, y `dotnet test` da `Total: 122 · OK: 122 · KO: 0`. En Development, `/health` responde `200`, el listado MISS la primera vez (161 ms en MVC y 138 ms en Razor Pages) y HIT en la segunda (`Age: 0`, menos de tres milisegundos), con el par `The response has been cached` y `Serving response from cache` en el log. El alta de un producto con el formulario pasa de cinco a seis filas con el aviso de TempData visible, la petición del aviso no se guarda, y la que viene detrás vuelve a MISS y a HIT. La compresión baja el listado un 84 % con `Content-Encoding: br`, y la página de rendimiento enseña `peticion 1 | calculos: 1` en la primera visita y `peticion 2 | calculos: 1` en la segunda. En Production, ambos contendedores arrancan con `Hosting environment: Production`, `/Config` pinta `MENSAJE-PROD`, `/health` sigue en `200` y la caché de salida también funciona.

## Errores frecuentes al tocarlo

| Error | Causa |
|-------|-------|
| El log escribe `The response could not be cached for this request` | La respuesta fija una cookie: en una vista cacheada, leer TempData sin comprobar la cookie de mensajes basta para que la política por defecto rechace guardarla |
| La segunda petición tarda lo mismo que la primera | Falta el atributo `[OutputCache]` en la acción o la página, o el middleware va antes de `UseRouting`, donde todavía no sabe a qué endpoint apunta |
| No aparece `Age` en la segunda petición | La primera no se llegó a guardar: busca un `Set-Cookie` en sus cabeceras, que es lo que la política rechaza |
| No aparece `X-Cache` | No existe: `Age` es la única marca de HIT de la caché de salida |
| El navegador no recibe el HTML reducido | Falta `Accept-Encoding` en la petición, o `EnableForHttps` si vas por HTTPS, porque sin él el framework no comprime |
| Un usuario ve el carrito de otro en el listado | La política no varía por `Cookie`: sin `SetVaryByHeader` con esa cabecera, todos comparten la misma respuesta |
| Al crear un producto el listado sigue viejo | No se llamó a `EvictByTagAsync` tras la escritura, o la etiqueta no coincide con la de la política |
| `CS0103: El nombre 'Context' no existe` | En páginas Razor Pages la propiedad es `HttpContext`; `Context` solo existe en las vistas MVC |
| `/health` devuelve `404` | Falta `builder.Services.AddHealthChecks()` en el contenedor o `app.MapHealthChecks("/health")` en el conducto |

## Qué mirar después

- **09-ProductosLocalizacion** — el tema 22: culture por cookie, recursos localizados y satellite assemblies.
