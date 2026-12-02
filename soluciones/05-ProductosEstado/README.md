# 05 - Productos Estado

El catálogo de los ejemplos anteriores con memoria: **un carrito guardado en la sesión del navegador, una cookie que recuerda cómo quieres ver el catálogo, TempData para los avisos que cruzan un redirect y ViewData para los datos sueltos de la vista**. Todo en **las dos visiones** (Razor Pages y MVC) sobre la misma capa de negocio compartida.

## Descripción

HTTP olvida: cada petición llega sola y el servidor no sabe quién vino antes. Los temas 17 y 18 enseñan los cuatro trucos con los que una web finge lo contrario, y este ejemplo los monta sobre dos cosas que cualquier tienda necesita: algo que lleves contigo mientras navegas (el carrito) y algo que quieras que te recuerden (cómo prefieres ver el catálogo).

| Pieza | Dónde vive |
|-------|-----------|
| Carrito sobre la sesión | `ProductosWeb.Shared/Services/Cart/` (`ICartService`, `CartService`) |
| Objetos completos en la sesión | `Shared/Extensions/SessionExtensions.cs` (`SetJson` y `GetJson`) |
| Preferencia de vista en cookie | `Shared/Extensions/ViewPreference.cs` |
| Configuración de la sesión | `Shared/Infrastructures/SessionConfig.cs` (`AddSessionState`) |
| Visión Razor Pages (puerto 5088) | `ProductosWeb.RazorPages/Pages/Carrito/` y `Pages/Productos/Vista.*` |
| Visión MVC (puerto 5087) | `ProductosWeb.Mvc/Controllers/CarritoController.cs` y `ProductosController.Vista` |
| Tests | `ProductosWeb.Test/` (sesión, carrito, cookie, ViewData y TempData) |

## Las vistas del ejemplo

| Vista | MVC | Razor Pages | Qué demuestra |
|-------|-----|-------------|---------------|
| Catálogo | `GET /Productos/Index` | `GET /Productos/Index` | ViewData y ViewBag, selector de vista y botón de añadir |
| Preferencia | `GET /Productos/Vista?modo=...` | `GET /Productos/Vista?modo=...` | Cookie con sus atributos y redirección al catálogo |
| Carrito | `GET /Carrito` | `GET /Carrito` | La sesión pintada en cada petición |
| Añadir, quitar y vaciar | `POST /Carrito/Anadir/{id}` | `POST /Carrito?handler=Anadir` | PRG con el aviso en TempData |
| Alta, edición, subir y descargar | igual que el ejemplo 04 | igual que el ejemplo 04 | sin cambios: lo nuevo es el estado |

La vista de fichas reutiliza la rejilla de tarjetas que ya existía en la hoja de estilos; lo único que se añade a `site.css` es el `.selector-vista` con su enlace activo.

## El carrito en la sesión

La sesión es un almacén por visitante que vive en el servidor; la cookie solo lleva el identificador. En `SessionConfig` se registra todo lo que hace falta y el porqué de cada línea:

```csharp
services.AddDistributedMemoryCache();   // donde viven los datos: la cookie solo trae el id
services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(20);  // inactividad antes de caducar
    options.Cookie.Name = nombreCookie;              // cada visión con la suya
    options.Cookie.HttpOnly = true;                  // JavaScript no la lee
    options.Cookie.IsEssential = true;               // no se bloquea por el aviso de cookies
});
services.AddHttpContextAccessor();      // para que el carrito, servicio compartido, llegue a la sesión
```

Cada visión nombra su cookie de sesión (`.AspNetCore.Session.Mvc` en una y `.AspNetCore.Session.RazorPages` en la otra) porque las cookies ignoran el puerto: sin nombres distintos, levantar las dos visiones en el mismo navegador (5087 y 5088) haría que cada visita a la otra visión rechazara la sesión y vaciara el carrito.

En el conducto de peticiones el orden importa: `UseRouting`, después `UseSession` y al final los endpoints. El carrito pide la sesión al contexto (`HttpContext.Session`) y, si no hay petición detrás, lanza una `InvalidOperationException` con mensaje claro en lugar de un `NullReferenceException` a medias.

La sesión solo guarda cadenas, así que cualquier objeto pasa por JSON: `SetJson` serializa y `GetJson` devuelve el objeto o el default del tipo si la clave no existe (la primera visita no tiene nada escrito). El layout pide el total al servicio en cada petición y pinta el contador del menú, así que el enlace "Carrito (N)" se recalcula solo.

Los tres movimientos del carrito cierran con el patrón Post-Redirect-Get: el POST devuelve `302` y el mensaje viaja en TempData. Añadir el mismo producto sube la cantidad en la misma línea en vez de repetirla, y quitar o vaciar avisan igual.

La sesión de este ejemplo vive en memoria: al parar el servidor se borran todos los carritos, y a los 20 minutos de inactividad caduca uno concreto. En un despliegue real con varios servidores la sesión se distribuye con Redis, que es lo que hace el ejemplo de despliegue.

**Ejemplo real:** YouTube recuerda si ves los vídeos en fila o en cuadrícula, y Amazon te mantiene el carrito mientras saltas de página en página. Aquí lo mismo: el carrito es la sesión y la preferencia es la cookie.

## La cookie de preferencia

El catálogo se puede ver como tabla o como fichas, y la elección se guarda en una cookie que escribe el servidor. El nombre y los valores válidos viven en `ViewPreference` para que las dos visiones lean y escriban exactamente lo mismo:

```csharp
Response.Cookies.Append(ViewPreference.CookieName, valor, new CookieOptions
{
    HttpOnly = true,                                    // el script de la página no la lee
    Expires = DateTimeOffset.UtcNow.AddDays(30),         // persistente, no de sesión
    SameSite = SameSiteMode.Lax,                        // no viaja en peticiones cruzadas
    Path = "/"                                          // vale para toda la aplicación
});
```

Es un `GET` a `/Productos/Vista?modo=...` que solo cambia una preferencia y redirige de vuelta al catálogo: no toca datos, así que no necesita POST ni token. Al leerla, un valor que el servidor no escribió (una cookie manipulada) cae en el modo de por defecto en vez de llegar a la vista.

Con la cookie puesta, el selector marca el enlace activo y el catálogo pinta una cosa u otra. La verificación es en **F12**, pestaña *Application > Cookies*: ahí se ven `preferencia_vista` con sus marcas y `.AspNetCore.Session`, la que lleva el identificador del carrito.

## ViewData y ViewBag

Los datos sueltos de la vista (el total de productos y el modo activo) viajan en `ViewData`, un diccionario que se llena antes de devolver la respuesta y se lee en la vista por la misma clave. `ViewBag` es la misma caja con otra puerta: una envoltura dinámica que permite escribir `ViewBag.TotalProductos` en vez de `ViewData["TotalProductos"]`.

En MVC la acción escribe uno por cada puerta (`ViewData["ModoVista"]` y `ViewBag.TotalProductos`) y la vista lee los dos por `ViewData`: lo que entra por una sale por la otra. En Razor Pages el PageModel no tiene `ViewBag` (escribirlo ahí no compila: error `CS0103`), así que todo entra por `ViewData`, y la vista puede leerlo con `ViewBag` igual, porque solo es una envoltura de ese mismo diccionario.

## TempData: el aviso que cruza el redirect

`TempData` es la contraparte del PRG: el POST no pinta nada, redirige, y el mensaje espera en la petición siguiente. Se guarda en una cookie protegida, se consume al primer GET que lo lee y desaparece solo: el mismo aviso no se ve dos veces. El catálogo y el carrito pintan los mismos bloques `mensaje-exito` y `mensaje-error`, y el humo comprueba exactamente eso: el aviso está en la primera visita y ya no en la segunda.

## Cómo ejecutarlo

```bash
dotnet restore
dotnet build
dotnet run --project ProductosWeb.RazorPages   # http://localhost:5088
dotnet run --project ProductosWeb.Mvc          # http://localhost:5087
```

La raíz de cada visión lleva al catálogo: en MVC la resuelve la ruta por defecto (`{controller}/{action}`), y en Razor Pages la página `Pages/Index`, que solo redirige, porque allí no hay rutas por defecto, solo páginas.

La base de datos es un `productos.db` local: en Development se borra y se siembra con cada arranque, así que siempre partes de los mismos 5 productos. Las subidas del ejemplo 04 siguen yendo a `wwwroot/uploads/productos/`, que el propio servicio crea si no existe.

## Tests

```bash
dotnet test
```

Noventa y dos pruebas: veinticinco de este ejemplo (la sesión como almacén de objetos con JSON, la preferencia de vista, el servicio del carrito sobre una sesión en memoria, el controlador y el PageModel del carrito, la página que escribe la cookie y el catálogo con ViewData y ViewBag) y las sesenta y siete del ejemplo anterior, que siguen en verde. Los tests del carrito no simulan el carrito: usan una `FakeSession` para montar exactamente lo que el middleware de sesión monta en cada petición real, y comprueban también que lo guardado en una petición sigue ahí en la siguiente.

## Verificación de las dos visiones

Las dos visiones se comprueban con la misma lista de aserciones: el catálogo arranca con el contador a cero y su total leído por ViewData, la cookie de preferencia sale con `httponly`, `samesite=lax` y caducidad, el modo pedido cambia el pintado (tabla y fichas) y un valor manipulado cae en el de por defecto, el carrito empieza vacío, añadir devuelve `302` con el aviso que cruza el redirect una sola vez, la misma línea sube de cantidad en vez de repetirse, quitar y vaciar avisan, otra sesión empieza de cero, y sigue pasando todo lo del ejemplo 04 (multipart, rechazos, descargas y altas). El estado tras la última revisión: build **0/0**, **92/92** tests, **160/160** comprobaciones de humo (80 por visión) y **0** caracteres no latinos en 88 ficheros.

## Errores frecuentes al tocarlo

| Error | Causa |
|-------|-------|
| La página de la preferencia se pinta vacía en vez de redirigir | Falta el `@model` en el `.cshtml`: sin esa línea la página no engancha su PageModel y el `OnGet` no llega a correr |
| El aviso de TempData "no aparece" en una comprobación automática | Razor codifica lo no ASCII (`ñ` se escribe `&#xF1;`) y las comillas (`&quot;`): comprueba el `data-testid`, no el literal |
| Un script de PowerShell maltrata los acentos | PowerShell 5.1 lee los `.ps1` como ANSI salvo que lleven BOM UTF-8 |
| El carrito sale vacío al reiniciar la app | La sesión vive en memoria con 20 minutos de inactividad: parar el servidor borra todos los carritos |
| `CS0103: el nombre 'ViewBag' no existe en el contexto actual` | `ViewBag` no existe en un PageModel; en ese lado todo entra por `ViewData` |
| El contador del menú no refleja lo que añades | El layout pide el total al servicio en cada petición: si no cambia, `UseSession` no está después de `UseRouting` |
| La cookie no aparece en F12 | Si no está, la acción que debía escribirla no llegó a ejecutarse; si está pero sin marcas, revisa el `CookieOptions` |

## Qué mirar después

- **06-ProductosIdentity** — el tema 19: identidad con cookies, login externo y autorización por políticas.
