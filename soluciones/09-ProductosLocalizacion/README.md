# 09 - Productos Localización

El catálogo que habla tu idioma: **cultura por query, por cookie de visita y por cabecera `Accept-Language`, recursos `.resx` con la clase marcadora, mensajes de validación en dos capas traducidos, formatos numéricos y de fecha que cambian solos y una caché de salida que no mezcla idiomas**. Todo en **las dos visiones** (Razor Pages y MVC) sobre la misma capa de negocio compartida.

## Descripción

El tema 22 enseña que localizar no es traducir una cadena: es decidir el idioma de cada petición, mirar el texto en el recurso que corresponde y dejar que la cultura pinte las cifras a su manera. Este ejemplo monta esa idea sobre el catálogo del ejemplo 08 y la deja funcionando en las dos visiones, con un conmutador ES/EN en el menú.

| Pieza | Dónde vive |
|-------|-----------|
| Opciones y middleware de localización | `ProductosWeb.Shared/Infrastructures/LocalizationConfig.cs` |
| Clase marcadora del recurso | `SharedResource.cs`, en la raíz de cada visión |
| Recursos neutro y en-US | `SharedResource.resx` y `SharedResource.en.resx`, en la raíz de cada visión |
| `IHtmlLocalizer` en las vistas | `_ViewImports.cshtml` de cada visión |
| Validación traducida en la puerta | `ValidationResultExtensions.AddToModelState(result, modelState, localizador)` |
| Conmutador de idioma | `IdiomaController.cs` en MVC y `Pages/Idioma.cshtml` en Razor Pages |
| Variación de caché por idioma | `OutputCacheConfig.cs` (`SetVaryByHeader` con `Cookie` y `Accept-Language`) |
| Tests | `Config/LocalizationConfigTests.cs`, `Localization/SharedResourceTests.cs`, `Localization/CultureFormatTests.cs`, `Controllers/IdiomaControllerTests.cs` y `Pages/IdiomaModelTests.cs` |

## Las vistas del ejemplo

| Vista | MVC | Razor Pages | Qué demuestra |
|-------|-----|-------------|---------------|
| Portada | `GET /` | `GET /` | Saludo, cifras y fecha pintados con la cultura de la petición |
| Conmutador | `GET /Idioma?lang=…` | `GET /Idioma?lang=…` | Valida el idioma, escribe la cookie de cultura y redirige a la raíz |
| Catálogo | `GET /Productos` | `GET /Productos` | Listado traducido cacheado por idioma, con `Age` en cada variante |
| Alta y edición | igual que el ejemplo 08 | igual que el ejemplo 08 | más etiquetas de campo, `data-val-*` y resumen de errores en el idioma pedido |
| Configuración, rendimiento, carrito y subida | igual que el ejemplo 08 | igual que el ejemplo 08 | sin cambios |

## De dónde sale la cultura de una petición

El framework decide la cultura de cada petición con una lista de proveedores, y el orden de la lista es el orden de prioridad. `LocalizationConfig` la monta con los tres que usa este ejemplo:

```csharp
opciones.RequestCultureProviders = new List<IRequestCultureProvider>
{
    proveedorQuery,                              // ?lang=en-US
    new CookieRequestCultureProvider(),          // .AspNetCore.Culture
    new AcceptLanguageHeaderRequestCultureProvider()  // Accept-Language
};
```

La query manda porque es la decisión explícita de quien escribe la URL; después viene la cookie, que es la memoria de la sesión anterior; y al final la cabecera del navegador, que es una preferencia general. El resultado se ve en la respuesta: la cabecera `Content-Language` sale siempre con la cultura con la que se atendió la petición.

```bash
curl -i "http://localhost:5095/?lang=en-US"
# Content-Language: en-US
```

Las opciones se registran con `services.Configure<RequestLocalizationOptions>` dentro de `AddAppLocalization`, y el conducto las lee con `app.UseRequestLocalization()` sin argumentos. Esa separación no es capricho: el middleware de localización necesita `IOptions<RequestLocalizationOptions>` en el contenedor, y el conmutador de idioma necesita las mismas opciones para comprobar qué culturas soporta la casa. Si se crearan sueltas en el `Program.cs`, el conmutador recibiría culturas vacías y cada cambio de idioma caería al español.

📌 **Ejemplo real:** Amazon cambia el idioma de la tienda según el país desde la URL, pero recuerda la elección en una cookie para que la visita siguiente empiece igual. Los tres proveedores de este ejemplo son exactamente esas tres señales.

> 💡 **Consejo:** Cuando algo falle con la cultura, mira primero `Content-Language` en F12, pestaña Network. Si no aparece o no es la esperada, el problema está en los proveedores; si aparece bien pero el texto no cambia, está en los recursos.

## El recurso: dos .resx y una clase marcadora

Cada visión tiene una clase marcadora y sus ficheros de recursos en la raíz del proyecto, junto a ella:

```csharp
namespace ProductosWeb.Mvc;

/// <summary>Clase marcadora del recurso de textos de la visión MVC.</summary>
public class SharedResource;
```

Sin `ResourcesPath`, el localizador construye la búsqueda con el nombre completo de la clase marcadora: `ProductosWeb.Mvc.SharedResource`. De ahí que los ficheros se llamen `SharedResource.resx` (neutro, en español) y `SharedResource.en.resx` (satélite en inglés) en la raíz de cada proyecto. La compilación saca los satélites a `bin/.../en/ProductosWeb.Mvc.resources.dll` y `bin/.../en/ProductosWeb.RazorPages.resources.dll`.

La regla de búsqueda tiene tres escalones:

| Paso | Qué pasa |
|------|----------|
| 1 | Se busca la clave en el `.resx` de la cultura activa (`en`) |
| 2 | Si falta, se cae al recurso neutro (español) |
| 3 | Si tampoco está, el localizador devuelve la propia clave |

El diseño de claves mezcla dos estilos a propósito:

- **Claves cortas** para lo que se referencia desde atributos: `Saludo`, `TituloPortada` y las claves de DataAnnotations (`ErrorNombreRequerido`, `ErrorPrecioRango`…), que se citan en el `ErrorMessage` del modelo.
- **La frase literal** para lo que se escribe en el código: los mensajes de FluentValidation (`"El precio debe ser mayor que cero"`), los textos del controlador y todas las etiquetas de las vistas (`"Catálogo de productos"`, `"{0} productos"`). La propia frase hace de clave, así que el mismo string que hay en la vista es el que hay que traducir.

El recurso neutro guarda los textos en español y el `en` las traducciones con la misma clave en los dos ficheros. Los tests comparan los dos conjuntos de claves para que una clave nueva no se quede sin traducción en una de las visiones.

📌 **Ejemplo real:** Los botones de Netflix ("Reproducir", "Añadir a Mi lista") salen del mismo recurso en todos los idiomas, y si falta una traducción la aplicación muestra el texto por defecto en lugar de romperse.

## Localizar una vista: IHtmlLocalizer

Las vistas reciben el localizador con una inyección en `_ViewImports.cshtml`, así que está disponible en todas ellas sin repetir nada:

```razor
@inject IHtmlLocalizer<SharedResource> Localizador
```

A partir de ahí, cada texto va entre corchetes. Los que llevan argumento usan el formato de composite:

```razor
<span data-testid="total-productos">@Localizador["{0} productos", ViewData["TotalProductos"]!]</span>
```

En español pinta `5 productos` y en inglés `5 products`; el mismo mecanismo con `"{0} uds."` pinta `60 uds.` y `60 pcs.`. El desplegable de categorías localiza los valores del enum buscando el nombre del valor como clave, así que `Accesorios` sale como `Accessories` y una categoría nueva solo necesita su entrada en los dos ficheros.

Los atributos `data-val-*` de validación en cliente también salen traducidos: el Tag Helper escribe en el HTML el mensaje que resuelve la DataAnnotation en la cultura de la petición, con lo que el navegador repite en el mismo idioma lo que ya dijo el servidor.

> 📝 **Nota:** El atributo `lang` del elemento `<html>` y la cabecera `Content-Language` dicen lo mismo en todo el documento. Son la marca con la que un lector de pantalla elige la voz y un buscador el idioma del contenido.

## La validación en los dos idiomas

El formulario tiene dos capas de validación y las dos hablan el idioma de la petición.

Las DataAnnotations llevan en el modelo claves cortas como mensaje:

```csharp
[Required(ErrorMessage = "ErrorNombreRequerido")]
[MaxLength(200, ErrorMessage = "ErrorNombreMaximo200")]
public string Nombre { get; set; } = string.Empty;
```

Y FluentValidation mantiene sus frases literales en el validador. La traducción de las dos capas ocurre en la puerta, al añadir los errores al modelo, con un único punto de entrada:

```csharp
var result = await _validador.ValidateAsync(model);
result.AddToModelState(ModelState, _localizador);
```

El localizador resuelve la clave de cada DataAnnotation y la frase de cada error de FluentValidation antes de que la vista pinte el resumen. Por eso el mismo POST inválido devuelve un resumen en inglés con `?lang=en-US` y en español sin query: la petición de arriba a abajo, desde el HTML hasta el mensaje del resumen, pasa por la misma cultura.

📌 **Ejemplo real:** Un formulario de registro de GitHub traduce tanto los mensajes del navegador como los del servidor, para que el error que ves coincida con el error que se comprueba.

> ⚠️ **Advertencia:** La traducción en la puerta no cambia el validador. `ProductFormValidator` sigue escrito en español y sus tests siguen leyendo español: lo que se traduce es el mensaje en el momento de mostrarlo, nunca la regla.

## Los formatos cambian solos con la cultura

El número no se formatea a mano, se forma a la cultura. La portada usa `ToString("C")`, `ToString("P0")` y `ToString("D")`; el catálogo usa `ToString("N2")`. Con la misma cifra:

| Formato | es-ES | en-US |
|---------|-------|-------|
| `0.21m.ToString("C")` | `0,21 €` | `$0.21` |
| `0.21m.ToString("P0")` | `21 %` | `21%` |
| `1299.00m.ToString("N2")` | `1.299,00` | `1,299.00` |
| `new DateTime(2026, 11, 10).ToString("D")` | `martes, 10 de noviembre de 2026` | `Tuesday, November 10, 2026` |

La coma y el punto se intercambian solos, el símbolo de moneda cambia de sitio y la fecha se reescribe. No hay ningún `if` de idioma en el código: el formato lo decide la cultura que el middleware fijó en la petición.

## El conmutador de idioma

El menú lleva dos enlaces, ES y EN, que apuntan al conmutador. La acción (o el `OnGet` de la página) hace tres cosas y no pinta nada:

```csharp
public IActionResult Index(string? lang)
{
    var cultura = SupportedCultures().FirstOrDefault(
        c => c.Name.Equals(lang, StringComparison.OrdinalIgnoreCase));

    // cultura válida: se escribe la cookie; si no, se queda la de casa
    Response.Cookies.Append(
        CookieRequestCultureProvider.DefaultCookieName,
        CookieRequestCultureProvider.MakeCookieValue(
            new RequestCulture(cultura?.Name ?? "es-ES")),
        new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1) });

    return Redirect("/");
}
```

Primero valida contra `SupportedCultures`, así que `?lang=fr-FR` no inventa un idioma: escribe la cookie en español y la portada sigue saliendo en español. Después escribe la cookie `.AspNetCore.Culture`, que es la que sobrevive a la siguiente petición, y redirige a la raíz, que ya se encarga de pintar en el idioma elegido.

La cookie es el mecanismo del tema 22: una vez escrita, todas las peticiones siguientes llevan la cultura sin query ni cabecera, y cada una repite el mismo camino por los proveedores.

> 💡 **Truco:** Prueba `GET /Idioma?lang=fr-FR` con curl y mira el `Set-Cookie`: verás `c=es-ES|uic=es-ES`. El conmutador nunca deja una cookie de un idioma que la aplicación no soporta.

## Caché de salida e idioma: la tercera dimensión

El listado se cachea con la política `productos` heredada del ejemplo 08, y el idioma añade una variación nueva. La clave de la caché de salida ya incluye la URL entera, query incluida, así que `?lang=en-US` tiene entrada propia sin tocar nada. Lo que la clave no incluye es la cabecera `Accept-Language`, y sin ella una respuesta en inglés se serviría a quien pide español:

```csharp
options.AddPolicy(Etiqueta, politica => politica
    .Expire(TimeSpan.FromSeconds(SegundosCaducidad))
    .Tag(Etiqueta)
    .SetVaryByHeader(new[] { "Cookie", "Accept-Language" }));
```

El resultado en vivo, con tarjeta de cookies, es el mismo par MISS-HIT de antes por cada idioma:

| Petición | Primera | Tercera |
|----------|---------|---------|
| `GET /Productos` (español) | MISS, sin `Age` | HIT con `Age: 0` |
| `GET /Productos?lang=en-US` | MISS, entrada propia | HIT con `Age: 0` |
| `GET /Productos` con `Accept-Language: en-US` | MISS, entrada propia | HIT con `Age: 0` |

La comprobación clave es la última fila: peticiones sin query y con cabecera en inglés comparten URL con las de español, y aun así cada idioma se guarda y se sirve por separado. Al volver a pedir en español, el listado sigue saliendo en español: ninguna variante envenena a la otra.

> 📝 **Nota:** El primer request de una sesión sin cookies aún no se cachea porque el anti-forgery fija su `Set-Cookie`. Con el tarjetero del navegador, la tercera petición ya es HIT, igual que en el ejemplo 08.

## Alcance: lo que sigue en español

Este ejemplo localiza lo que enseña el tema 22: portada, menú, listado, etiquetas y botones del formulario, mensajes de validación en las dos capas y los mensajes propios de alta y edición. El resto sigue en español, y está así a propósito para que la lección no se pierda de vista:

- Los marcadores de posición de los campos (`Ej: Smartphone Aurora X5`, `Qué es y para quién va`).
- Los mensajes de TempData, de subida de ficheros y de las páginas de Configuración, Rendimiento, Carrito y Subir.
- La etiqueta del campo `Etiquetas`, que no tiene entrada en el recurso.

Ampliar el alcance es añadir entradas a los dos `.resx` y envolver el texto con `Localizador[...]`; el mecanismo ya está cableado en todas las vistas.

## Cómo ejecutarlo

```bash
dotnet restore
dotnet build
dotnet run --project ProductosWeb.Mvc          # http://localhost:5095
dotnet run --project ProductosWeb.RazorPages   # http://localhost:5096
```

La raíz de cada visión lleva a la portada localizada y el menú añade el selector ES/EN. La base de datos es un `productos.db` local que en Development se borra y se siembra con cada arranque: siempre partes de los mismos 5 productos.

Para verlo funcionando, abre F12, pestaña Network:

- Pide `/` y después `/?lang=en-US`: cambia `Content-Language`, el saludo, la moneda y la fecha.
- Pide `/Idioma?lang=en-US` y recarga `/` sin query: la cookie mantiene el inglés.
- Pide `/Productos` tres veces con el mismo tarjetero: la tercera trae `Age: 0`.
- Abre `/Productos/Crear?lang=en-US` y envía el formulario vacío: el resumen de errores llega en inglés, incluidos los `data-val-*` del HTML.

Para verlo en Production se quita el perfil de arranque y se fija el puerto:

```bash
ASPNETCORE_ENVIRONMENT=Production dotnet run --project ProductosWeb.Mvc -c Release --no-launch-profile --urls http://localhost:5095
```

La localización funciona igual en Production: `/health` responde `200` y `/Config` pinta `MENSAJE-PROD`.

## Tests

```bash
dotnet test
```

Ciento cincuenta pruebas: las veintiocho nuevas de este ejemplo, más las ciento veintidós anteriores, que siguen en verde. Las nuevas se reparten en cinco frentes:

- **Las siete de la responsabilidad de localización**, montadas contra el conducto real con `UseAppLocalization` y un terminal que anota la cultura con la que llega cada petición: query, cabecera, prioridad de la cookie, consulta al español y `Content-Language`.
- **Las siete del conmutador** entre `IdiomaControllerTests` (cuatro) e `IdiomaModelTests` (tres): idioma soportado, no soportado, ausente y cadena imposible, comprobando siempre cookie y redirección.
- **Las ocho de los recursos**, con el localizador real de la casa contra los `.resx` de cada visión: saludo en los dos idiomas, claves de DataAnnotations, frases de FluentValidation, formatos con argumento, nombres del enum, clave desconocida y paridad de claves entre las dos visiones.
- **Las cinco de formatos culturales**, que fijan la cultura a mano y comprueban que la misma cifra se pinta de dos formas.
- **La de la caché de salida por idioma**, que pide el listado con `Accept-Language` distinto y comprueba que cada idioma tiene su entrada y que la repetición sale de la caché.

> 📝 **Nota:** Los tests de controladores y páginas usan un `FakeStringLocalizer<T>` que devuelve la propia clave, igual que el localizador real cuando no encuentra traducción. Así los mensajes en español, que son la clave, salen idénticos sin necesidad de montar recursos en el proyecto de tests. Los `.resx` de verdad se prueban aparte, en `SharedResourceTests`, con el localizador real.

## Verificación de las dos visiones

Las dos visiones se comprueban con la misma lista. `dotnet build` termina con cero errores y cero advertencias, y `dotnet test` da `Total: 150 · OK: 150 · KO: 0`.

En Development, `/health` responde `200` en los dos puertos. La portada sale en español por defecto con `Content-Language: es-ES` (`Hola`, `0,21 €`, `21 %`, fecha larga en español) y en inglés con `?lang=en-US` o con `Accept-Language: en-US` (`Hello`, `$0.21`, `21%`, `Tuesday, November 10, 2026`), con el menú completo traducido en los dos casos. El conmutador responde `302` con su `Set-Cookie` de cultura, la portada con esa cookie ya sale en el idioma elegido, y `?lang=fr-FR` escribe la cookie en español y la portada no cambia.

El listado cachea cada idioma por separado: MISS la primera vez, HIT con `Age: 0` en la tercera tanto en español como en inglés por query como en inglés por cabecera, sin envenenarse entre variantes. El formulario de alta con `?lang=en-US` pinta `New product`, etiquetas y botones en inglés, opciones del enum, casilla `New arrival` y `data-val-*` traducidos (52 atributos); el POST inválido devuelve el resumen con las dos capas en inglés (`The product name is required`, `The price must be greater than zero`) y, sin query, las mismas dos capas en español. Los satélites `en/ProductosWeb.Mvc.resources.dll` y `en/ProductosWeb.RazorPages.resources.dll` están en disco.

En Production, ambas visiones arrancan con `Hosting environment: Production`, `/health` responde `200`, la portada cambia de idioma igual que en Development y `/Config` pinta `MENSAJE-PROD`.

## Errores frecuentes al tocarlo

| Error | Causa |
|-------|-------|
| El localizador devuelve la propia clave en lugar del texto | El `.resx` no está en la raíz del proyecto o el nombre no empieza por el de la clase marcadora, y la búsqueda no da con él |
| Todas las peticiones salen en español aunque la URL lleve `?lang=en-US` | Las opciones no están en el contenedor: `RequestLocalizationOptions` debe registrarse con `services.Configure`, porque el middleware las lee de ahí con `IOptions` |
| El conmutador siempre vuelve al español | Recibe las opciones vacías, o valida contra una lista distinta de la que registra `AddAppLocalization` |
| El listado cacheado sale en el idioma equivocado | Falta `Accept-Language` en `SetVaryByHeader`: la query ya va sola en la clave, la cabecera no |
| Los mensajes de validación en cliente salen en español en una petición inglesa | Los `data-val-*` salen de las DataAnnotations: comprueba que `AddDataAnnotationsLocalization` apunta a `typeof(SharedResource)` y que la vista inyecta el localizador |
| El desplegable de categorías muestra los nombres del enum sin traducir | Se usó `GetEnumSelectList` directo; hay que buscar cada nombre del enum en el recurso |
| `?lang=fr-FR` lanza `CultureNotFoundException` | El conmutador no valida la cadena contra `SupportedCultures` antes de construir la cultura |
| No existe la carpeta `bin/.../en/` | No se ha compilado desde que se añadió el `SharedResource.en.resx`, o el fichero no está en la raíz del proyecto |

## Qué mirar después

- **10-ProductosTesting** — el tema 24: pirámide de pruebas, integración con `WebApplicationFactory` y flujos de compra con Playwright.
